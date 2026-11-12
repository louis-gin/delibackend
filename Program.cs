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
