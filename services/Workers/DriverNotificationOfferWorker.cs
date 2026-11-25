namespace delibackend.services.Workers;

public class DriverNotificationOfferWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;

    public DriverNotificationOfferWorker(IServiceScopeFactory serviceScopeFactory,IConfiguration configuration)
    {
        _scopeFactory = serviceScopeFactory;
        _configuration = configuration;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalTime = _configuration.GetValue("BackGroundWorkers:DriverNotificationOfferWorkerTimerInSec",60);
        
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(intervalTime)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.NotifyDriverOffer(stoppingToken);
        }
    }
}