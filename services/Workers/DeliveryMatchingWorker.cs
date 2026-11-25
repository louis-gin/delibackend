namespace delibackend.services.Workers;

public class DeliveryMatchingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    public DeliveryMatchingWorker(IServiceScopeFactory serviceScopeFactory,IConfiguration configuration)
    {
        _scopeFactory = serviceScopeFactory;
        _configuration = configuration;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalTime = _configuration.GetValue("BackGroundWorkers:DeliveryMatchingWorkerTimerInSec",60);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(intervalTime)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.MatchDriverAsync(stoppingToken);
        }
    }
}