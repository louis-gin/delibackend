using Amazon.SQS;
using Amazon.SQS.Model;

namespace delibackend.services.Workers;

public class DriverNotificationOfferWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IAmazonSQS _sqs;
    private readonly ILogger<DriverNotificationOfferWorker> _logger;

    public DriverNotificationOfferWorker(IServiceScopeFactory serviceScopeFactory, IConfiguration configuration,
        IAmazonSQS sqs, ILogger<DriverNotificationOfferWorker> logger)
    {
        _scopeFactory = serviceScopeFactory;
        _configuration = configuration;
        _sqs = sqs;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queueUrl = _configuration["AWSConfig:deliveryOrderQueue:notificationQueueConfig:Url"];
        if (string.IsNullOrWhiteSpace(queueUrl))
            throw new InvalidOperationException("Driver notification queue URL is missing.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var response = await _sqs.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl = queueUrl,
                    MaxNumberOfMessages = _configuration.GetValue("AWSConfig:deliveryOrderQueue:notificationQueueConfig:NumberOfMessageToProcess",1),
                    WaitTimeSeconds = _configuration.GetValue("AWSConfig:deliveryOrderQueue:notificationQueueConfig:QueuePollingTimeSecond",20),
                    VisibilityTimeout = _configuration.GetValue("AWSConfig:deliveryOrderQueue:notificationQueueConfig:MessageVisibilityTimeOut",120)
                }, stoppingToken);

            _logger.LogInformation("notification sqs queue receive message!!!");
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IDeliveryService>();

                // Queue events wake the outbox dispatcher; the database owns the payloads.
                // Also drain after empty polls in case matching completed after its queue event.
                await service.NotifyDriverOffer(stoppingToken);

                if (response.Messages != null)
                {
                    foreach (var message in response.Messages)
                    {
                        _logger.LogInformation($"sqs message : {message.Body}!!!");
                        await _sqs.DeleteMessageAsync(new DeleteMessageRequest
                        {
                            QueueUrl = queueUrl,
                            ReceiptHandle = message.ReceiptHandle
                        }, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Driver notification failed; unacknowledged messages remain available for redelivery.");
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
