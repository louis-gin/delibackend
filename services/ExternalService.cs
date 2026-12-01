using System.Text.Json;
using Amazon.Runtime;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using delibackend.model;
using delibackend.model.DB;
using MessageAttributeValue = Amazon.SimpleNotificationService.Model.MessageAttributeValue;

namespace delibackend.services;

public class ExternalService(IConfiguration configuration,
IAmazonSimpleNotificationService awsSnsClient,IAmazonSQS amazonSQS) : IExternalService
{
    private readonly IConfiguration _configuration = configuration;
    private readonly IAmazonSimpleNotificationService _awsSnsClient = awsSnsClient;
    private readonly IAmazonSQS _awsSqsClient = amazonSQS;
    public async Task CreateEvent(DeliveryStatus deliveryStatus,string jsonMessageBody)
    {
        try
        {
        
        var request = new PublishRequest()
        {
          TopicArn = _configuration.GetValue("AWSConfig:deliveryOrderQueue:snsTopicArn",""),
          Message = jsonMessageBody,
          MessageAttributes = new Dictionary<string, MessageAttributeValue>
            {
                ["eventType"] = new MessageAttributeValue
                {
                    DataType = "String",
                    // Convert the enum to its string name (e.g., "OrderPaid")
                    StringValue = deliveryStatus.ToString()
                }
            }  
        };

        await _awsSnsClient.PublishAsync(request);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"AWS SNS topic publish fial :: {ex.Message}");
        }
        
    }

    public async Task<DeliverySearchMessage?> ReceiveEvent(CancellationToken cancellationToken)
    {
        var response = await _awsSqsClient.ReceiveMessageAsync(new ReceiveMessageRequest
        {
            QueueUrl = QueueUrl,
            MaxNumberOfMessages = 1,
            WaitTimeSeconds = 20,
            VisibilityTimeout = 120
        }, cancellationToken);

        var message = response.Messages?.FirstOrDefault();
        if (message == null)
            return null;

        // SNS subscriptions may wrap the delivery JSON unless raw delivery is enabled.
        using var envelope = JsonDocument.Parse(message.Body);
        var body = envelope.RootElement;
        if (body.ValueKind == JsonValueKind.Object && body.TryGetProperty("Message", out var snsMessage))
        {
            using var payload = JsonDocument.Parse(snsMessage.GetString() ?? "null");
            body = payload.RootElement.Clone();
        }

        if (body.ValueKind != JsonValueKind.Object ||
            !body.TryGetProperty("orderId", out var orderId) ||
            orderId.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(orderId.GetString()))
            throw new JsonException("Delivery search message must contain an orderId.");

        return new DeliverySearchMessage(orderId.GetString()!, message.ReceiptHandle);
    }

    public async Task RetryDeliverySearch(string orderId, CancellationToken cancellationToken)
    {
        await _awsSqsClient.SendMessageAsync(new SendMessageRequest
        {
            QueueUrl = QueueUrl,
            MessageBody = JsonSerializer.Serialize(new { orderId }),
            DelaySeconds = 30
        }, cancellationToken);
    }

    public async Task DeleteEvent(string receiptHandle, CancellationToken cancellationToken)
    {
        await _awsSqsClient.DeleteMessageAsync(new DeleteMessageRequest
        {
            QueueUrl = QueueUrl,
            ReceiptHandle = receiptHandle
        }, cancellationToken);
    }

    private string QueueUrl => _configuration["AWSConfig:deliveryOrderQueue:queueUrl"]
        ?? throw new InvalidOperationException("Delivery search queue URL is missing.");
}
