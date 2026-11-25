using delibackend.services;

namespace delibackend.Configurations;

public class DeliverySearchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;

    public DeliverySearchWorker(IServiceScopeFactory scopeFactory,IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalTime = _configuration.GetValue("BackGroundWorkers:DeliverySearchWorkerTimerInSec",60);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(intervalTime)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope =_scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.StartPendingSearchesAsync(stoppingToken);

        }
    }
}