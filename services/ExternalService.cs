using System.Text.Json;
using Amazon.Runtime;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using delibackend.model.DB;
using MessageAttributeValue = Amazon.SimpleNotificationService.Model.MessageAttributeValue;

namespace delibackend.services;

public class ExternalService(IConfiguration configuration,
IAmazonSimpleNotificationService awsSnsClient,IAmazonSQS amazonSQS) : IExternalService
{
    private readonly IConfiguration _configuration = configuration;
    private readonly IAmazonSimpleNotificationService _awsSnsClient = awsSnsClient;
    private readonly IAmazonSQS _awsSqsClient = amazonSQS;
    public async Task CreateEvent(DeliveryStatus deliveryStatus,string orderId)
    {
        try
        {
        
        var request = new PublishRequest()
        {
          TopicArn = _configuration.GetValue("AWSConfig:deliveryOrderQueue:snsTopicArn",""),
          Message = JsonSerializer.Serialize(new
          {
              orderId = orderId
          }),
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

    public async Task ReceiveEvent()
    {
       try
        {
         var request = new ReceiveMessageRequest()
         {
             QueueUrl = _configuration.GetValue("AWSConfig:deliveryOrderQueue:queueUrl","")
         };

         var response = await _awsSqsClient.ReceiveMessageAsync(request);
        
        if(response != null && response.HttpStatusCode == System.Net.HttpStatusCode.OK
        && response.Messages != null){

         foreach (var message in response.Messages)
         {
            Console.WriteLine($"Receive SQS message :: ${message.Body}");
         }
        }
        }
        catch(Exception ex)
        {
            Console.WriteLine($"AWS SQS message receive fail : {ex.Message}!!!!");
        }
    }
}