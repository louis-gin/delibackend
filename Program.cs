using Amazon;
using Amazon.Runtime;
using Amazon.SimpleNotificationService;
using Amazon.SQS;
using delibackend.Configurations;
using delibackend.model;
using delibackend.model.DB;
using delibackend.Repository;
using delibackend.services;
using delibackend.services.Hubs;
using delibackend.services.Workers;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddOptions<MapBoxApiSetting>()
.Bind(builder.Configuration.GetSection(MapBoxApiSetting.SectionName))
.Validate(settings => !String.IsNullOrEmpty(settings.Accesstoken),"Invalid Mapbox api access token!")
.ValidateOnStart();

builder.Services.AddHttpClient<ILocationCoordinatorService,LocationCoordinatorService>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<MapBoxApiSetting>>().Value;

    client.BaseAddress = new Uri(settings.Url);
});

builder.Services.AddSingleton<IAmazonSimpleNotificationService>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var accessKey = config["AWSConfig:deliveryOrderQueue:accessKey"];
    var secretKey = config["AWSConfig:deliveryOrderQueue:secretAccessKey"];

    var credentials = new BasicAWSCredentials(accessKey, secretKey);
    return new AmazonSimpleNotificationServiceClient(credentials, RegionEndpoint.APSoutheast1);
});

builder.Services.AddSingleton<IAmazonSQS>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var accessKey = config["AWSConfig:deliveryOrderQueue:accessKey"];
    var secretKey = config["AWSConfig:deliveryOrderQueue:secretAccessKey"];

    var credentials = new BasicAWSCredentials(accessKey, secretKey);

    return new AmazonSQSClient(credentials,RegionEndpoint.APSoutheast1);
});

builder.Services.AddScoped<IDeliveryService,DeliveryService>();
builder.Services.AddScoped<IDeliveryRepository,DeliveryRepository>();
builder.Services.AddScoped<IDriverRepository,DriverRepository>();
builder.Services.AddScoped<IExternalService,ExternalService>();


builder.Services.AddDbContext<AppDBContext>(options => 
  options.UseNpgsql(builder.Configuration.GetConnectionString("Defaultconnection"))
);

// builder.Services.AddScoped<ILocationCoordinatorService, LocationCoordinatorService>();
builder.Services.AddHostedService<DeliverySearchWorker>();
// builder.Services.AddHostedService<DeliveryMatchingWorker>();
builder.Services.AddHostedService<DriverNotificationOfferWorker>();
builder.Services.AddHostedService<DeliveryOfferExpirationWorker>();


builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider,DriverUserIdProvider>();


var app = builder.Build();

  
//     // 38.90727170823428, -77.03668257028977
// List < Delivery> sampleData = [
//     // Delivery()
//   new Delivery(
//     orderId: "434567",
//     deliveryInstruction: "deliveryInstruction",
//     deliveryLocation: new Location(
//       address: "Thu Nandar St",
//       phoneNumber: "12345",
//       latitude: 16.825395244231377,
//       longitude: 96.19209492497447
//     ),
//     pickupLocation: new Location(
//       address: "Bo Min Yaung St",
//       phoneNumber: "34445",
//       latitude: 16.869676066499864,
//       longitude: 96.18605571736485
//     ),
//     status: DeliveryStatus.Orderplaced,
//     Package: new Package(
//       PackageType: 1,
//       PackageWeight: 3,
//       PackageDimension: new Dimension(Length: 1, Width: 2, Height: 3)
//     )
//   ),
//   new Delivery(
//     orderId: "434566",
//     deliveryInstruction: "test delivery instruction",
//     deliveryLocation: new Location(
//       address: "Big Bear Cafe",
//       phoneNumber: "12345",
//       latitude: 38.90779692955027,
//       longitude: -77.01271014389579
//     ),
//     pickupLocation: new Location(
//       address: "The Glenwood Cemetry",
//       phoneNumber: "34445",
//       latitude: 38.92061462633483,
//       longitude: -77.0066061839505
//     ),
//     status: DeliveryStatus.Orderplaced,
//     Package: new Package(
//       PackageType: 1,
//       PackageWeight: 3,
//       PackageDimension: new Dimension(Length: 1, Width: 2, Height: 3)
//     )
//   ),
// ];


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<LocationHub>("/locationHub");

app.MapPost("/calculate",async (Delivery request, ILocationCoordinatorService service) => {
    var result = await service.CalculateDrivingDistance(request);

    return Results.Json(result);
});

app.MapPost("/api/customer/delivery", async (Delivery request,int customerId,IDeliveryService service) =>
{
     if(customerId > 0)
    {
        request = new Delivery(
orderId: request.orderId,
deliveryInstruction: request.deliveryInstruction,
pickupLocation: request.pickupLocation,
deliveryLocation: request.deliveryLocation,
status: request.status,
package: request.package,
customerUserId: customerId
        );
    }
  var result = await service.PlaceDeliveryOrder(request);

  return Results.Json(result);
});

app.MapPost("/api/driver/offer/accept",async (DriverOffer request,IDeliveryService service) =>
{
    var result = await service.AcceptDeliveryOrderOffer(request);

    return Results.Json(result);
});

app.MapPost("/api/driver/offer/reject",async (DriverOffer request,IDeliveryService service) =>
{
    var result = await service.AcceptDeliveryOrderOffer(request);

    return Results.Json(result);
});

app.MapGet("/api/driver/delivery/order/{orderId}",async (string orderId,IDeliveryService service) =>
{
    var data = await service.GetDeliveryOrder(orderId);
    return Results.Json(data);
});

// app.MapGet("/api/driver/delivery/{driverId}",async(int driverId,IDeliveryService service) =>
// {
//   var data = await service.GetDeliveriesWithStatus(DeliveryStatus.Assigned,driverId);
//    return Results.Json(data); 
// });

app.MapGet("/api/driver/delivery/active",async(int driverId,IDeliveryService service) =>
{
  var data = await service.GetDriverActiveDelivery(driverId);
   return Results.Json(data); 
});

app.MapGet("/api/driver/delivery/history/{deliveryId}",async(string deliveryId,int driverId,IDeliveryService service) =>
{
  var data = await service.GetDriverDeliveryHistoryById(deliveryId,driverId);
   return Results.Json(data); 
});

app.MapGet("/api/driver/delivery/history",async(int driverId,IDeliveryService service) =>
{
  var data = await service.GetDriverDeliveryHistory(driverId);
   return Results.Json(data); 
});

app.MapPost("/api/driver/delivery/{deliveryId}/pickup", async(string deliveryId,int driverId,IDeliveryService service) => {
    
    var result = await service.MarkDeliveryPickup(deliveryId: deliveryId,driverId);

    return Results.Json(result);
});

app.MapPost("/api/driver/delivery/{deliveryId}/intransit",async (string deliveryId, int driverId, IDeliveryService service) =>
{
    var result = await service.MarkDeliveryInTrasit(deliveryId,driverId);

    return Results.Json(result);
});

app.MapPost("/api/driver/delivery/{deliveryId}/delivered", async (string deliveryId, int driverId, IDeliveryService service) =>
{
    var result = await service.MarkDelieryDelivered(deliveryId, driverId);

    return Results.Json(result);
});

app.MapPost("/api/driver/delivery/{deliveryId}/cancel",async(string deliveryId, int driverId, IDeliveryService service)=>
{
    var result = await service.MarkDeliveryCancel(deliveryId,driverId);

    return Results.Json(result);
});

app.MapPost("/api/customer/delivery/{deliveryId}/cancel", async (string deliveryId, int customerId, IDeliveryService service) =>
{
    var result = await service.CancelDelivery(deliveryId,customerId);

    return Results.Json(result);
});

app.Run();

