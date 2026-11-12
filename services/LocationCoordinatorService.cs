using System.Text.Json;
using delibackend.Configurations;
using delibackend.model;
using Microsoft.Extensions.Options;

namespace delibackend.services;

public class LocationCoordinatorService : ILocationCoordinatorService
{
    private readonly MapBoxApiSetting mapBoxApiSetting;
    private readonly HttpClient _httpClient;
    public LocationCoordinatorService(IOptions<MapBoxApiSetting> options,HttpClient httpClient)
    {
        mapBoxApiSetting = options.Value;
        _httpClient = httpClient;
    }
    public async Task<string> CalculateDrivingDistance(Delivery delivery)
    {
        string coordinates = $"{delivery.pickupLocation.longitude},{delivery.pickupLocation.latitude};{delivery.destinationLocation.longitude},{delivery.destinationLocation.latitude}";
        
        var url = 
            $"directions/v5/mapbox/driving/{coordinates}"+
            $"?access_token={Uri.EscapeDataString(mapBoxApiSetting.Accesstoken)}" +
            "&overview=false";

        using var response = await _httpClient.GetAsync(url);

        if(!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Fail to calculate driving distance : {response.StatusCode}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync();

        using var json = await JsonDocument.ParseAsync(stream);

        var routes = json.RootElement.ToString();
        
        return routes;
    }
}