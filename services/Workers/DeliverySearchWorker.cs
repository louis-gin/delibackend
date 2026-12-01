using delibackend.model;
using delibackend.model.DB;
using delibackend.Repository;
using delibackend.services;

namespace delibackend.Configurations;

public class DeliverySearchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeliverySearchWorker> _logger;

    public DeliverySearchWorker(IServiceScopeFactory scopeFactory, ILogger<DeliverySearchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Delivery search worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var external = scope.ServiceProvider.GetRequiredService<IExternalService>();
                var message = await external.ReceiveEvent(stoppingToken);
                if (message == null)
                    continue;

                var repository = scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
                var delivery = await repository.GetDelivery(message.OrderId);
                if (delivery != null &&
                    await repository.CheckDeliveryOfferExist(delivery.Id, stoppingToken) != true)
                {
                    if (delivery.OrderStatus == DeliveryStatus.PlacedOrder ||
                        delivery.OrderStatus == DeliveryStatus.SearchingDriver)
                    {
                        await repository.StartDeliverySearch(message.OrderId, stoppingToken);
                        if (!await repository.ExpireDeliverySearch(message.OrderId, stoppingToken))
                        {
                            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();
                            var status = await service.MatchDriverAsync(message.OrderId, stoppingToken);
                            if (status == DispatchStatus.NoDriverFound &&
                                !await repository.ExpireDeliverySearch(message.OrderId, stoppingToken))
                                await external.RetryDeliverySearch(message.OrderId, stoppingToken);
                        }
                    }
                }

                // Acknowledge only after matching or scheduling a retry succeeds.
                await external.DeleteEvent(message.ReceiptHandle, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delivery search failed; the message remains available for redelivery.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
