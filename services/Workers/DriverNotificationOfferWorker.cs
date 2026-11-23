namespace delibackend.services.Workers;

public class DriverNotificationOfferWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DriverNotificationOfferWorker(IServiceScopeFactory serviceScopeFactory)
    {
        _scopeFactory = serviceScopeFactory;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(20)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.NotifyDriverOffer(stoppingToken);
        }
    }
}