namespace delibackend.services.Workers;

public class DeliveryMatchingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DeliveryMatchingWorker(IServiceScopeFactory serviceScopeFactory)
    {
        _scopeFactory = serviceScopeFactory;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(10)
        );

        while(await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = _scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

            await service.MatchDriverAsync(stoppingToken);
        }
    }
}