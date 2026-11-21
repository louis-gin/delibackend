using delibackend.services;

namespace delibackend.Configurations;

public class DeliverySearchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DeliverySearchWorker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(10)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope =_scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.StartPendingSearchesAsync(stoppingToken);

        }
    }
}