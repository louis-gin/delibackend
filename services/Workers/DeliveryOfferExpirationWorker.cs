using delibackend.model.DB;
using delibackend.Repository;

namespace delibackend.services.Workers;

public class DeliveryOfferExpirationWorker(IServiceScopeFactory serviceScopeFactory, IConfiguration configuration,
    ILogger<DeliveryOfferExpirationWorker> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory = serviceScopeFactory;
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<DeliveryOfferExpirationWorker> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalTime = _configuration.GetValue("BackGroundWorkers:DeliverWorkerTyOfferExpirationimerInSec",60);
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(intervalTime)
        );

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();
                    var repository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
                    var external = scope.ServiceProvider.GetRequiredService<IExternalService>();

                    await service.MarkExpireDeliveryOfferAsExpired(stoppingToken);
                    var deliveries = await repository.GetDeliveriesNeedingOfferRetry(stoppingToken);
                    foreach (var delivery in deliveries)
                    {
                        stoppingToken.ThrowIfCancellationRequested();
                        if (string.IsNullOrWhiteSpace(delivery.OrderId))
                            continue;

                        try
                        {
                            // Initialize deadlines for deliveries created before deadline support.
                            await repository.StartDeliverySearch(delivery.OrderId, stoppingToken);
                            if (await repository.ExpireDeliverySearch(delivery.OrderId, stoppingToken))
                                continue;

                            // Matching or acceptance may have changed the delivery since the sweep began.
                            var current = await repository.GetDelivery(delivery.OrderId);
                            if (current?.OrderStatus != DeliveryStatus.SearchingDriver ||
                                current.DriverId.HasValue ||
                                await repository.CheckDeliveryOfferExist(current.Id, stoppingToken) == true)
                                continue;

                            if (current.SearchDeadlineAt <= DateTime.UtcNow)
                            {
                                await repository.ExpireDeliverySearch(delivery.OrderId, stoppingToken);
                                continue;
                            }

                            await external.RetryDeliverySearch(delivery.OrderId, stoppingToken);
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            // Keep failed offers eligible so the next sweep can retry a failed send.
                            _logger.LogError(ex, "Failed to recover delivery {OrderId}; retrying on the next sweep.",
                                delivery.OrderId);
                        }
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Delivery offer expiration sweep failed; retrying on the next sweep.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown, including cancellation while waiting for the timer.
        }
    }
}
