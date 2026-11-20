using delibackend.Configurations;
using delibackend.model;
using delibackend.services;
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

// builder.Services.AddScoped<ILocationCoordinatorService, LocationCoordinatorService>();

var app = builder.Build();

  
    // 38.90727170823428, -77.03668257028977
List < Delivery> sampleData = [
    // Delivery()
  new Delivery(
    orderId: "434567",
    deliveryInstruction: "deliveryInstruction",
    deliveryLocation: new Location(
      address: "Thu Nandar St",
      phoneNumber: "12345",
      latitude: 16.825395244231377,
      longitude: 96.19209492497447
    ),
    pickupLocation: new Location(
      address: "Bo Min Yaung St",
      phoneNumber: "34445",
      latitude: 16.869676066499864,
      longitude: 96.18605571736485
    ),
    status: DeliveryStatus.Orderplaced,
    Package: new Package(
      PackageType: 1,
      PackageWeight: 3,
      PackageDimension: new Dimension(Length: 1, Width: 2, Height: 3)
    )
  ),
  new Delivery(
    orderId: "434566",
    deliveryInstruction: "test delivery instruction",
    deliveryLocation: new Location(
      address: "Big Bear Cafe",
      phoneNumber: "12345",
      latitude: 38.90779692955027,
      longitude: -77.01271014389579
    ),
    pickupLocation: new Location(
      address: "The Glenwood Cemetry",
      phoneNumber: "34445",
      latitude: 38.92061462633483,
      longitude: -77.0066061839505
    ),
    status: DeliveryStatus.Orderplaced,
    Package: new Package(
      PackageType: 1,
      PackageWeight: 3,
      PackageDimension: new Dimension(Length: 1, Width: 2, Height: 3)
    )
  ),
];


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/calculate",async (Delivery request, ILocationCoordinatorService service) => {
    var result = await service.CalculateDrivingDistance(request);

    return Results.Json(result);
});

app.MapGet("/deliveries/{orderId}",(string orderId) =>
{
    var data =sampleData.FirstOrDefault(w => w.orderId == orderId);
    return Results.Json(data);
});

app.MapGet("/deliveries",async() =>
{
  
   return Results.Json(sampleData); 
});
var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();



record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
