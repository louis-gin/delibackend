namespace delibackend.services.Workers;

public class DeliveryOfferExpirationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IConfiguration _configuration;

    public DeliveryOfferExpirationWorker(IServiceScopeFactory serviceScopeFactory,IConfiguration configuration)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _configuration = configuration;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalTime = _configuration.GetValue("BackGroundWorkers:DeliverWorkerTyOfferExpirationimerInSec",60);
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(intervalTime)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _serviceScopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.MarkExpireDeliveryOfferAsExpired(stoppingToken);
        }
    }
}