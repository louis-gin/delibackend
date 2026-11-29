using delibackend.services;

namespace delibackend.Configurations;

public class DeliverySearchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeliverySearchWorker> _logger;

    public DeliverySearchWorker(IServiceScopeFactory scopeFactory,ILogger<DeliverySearchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // int intervalTime = _configuration.GetValue("BackGroundWorkers:DeliverySearchWorkerTimerInSec",60);

        // using var timer = new PeriodicTimer(
        //     TimeSpan.FromSeconds(intervalTime)
        // );

        // while(await timer.WaitForNextTickAsync(stoppingToken))

        _logger.LogInformation("Delivery Searh Worker started.");

        while(!stoppingToken.IsCancellationRequested)
        {
           try
            {
                 using var scope =_scopeFactory.CreateScope();

            var service = scope.ServiceProvider.GetRequiredService<IExternalService>();

            await service.ReceiveEvent();
            }
            catch(Exception ex)
            {
                _logger.LogError("Delivery search worker got Exception::{erroMessage}",ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken);
            }

        }
    }
}