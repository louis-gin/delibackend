using System.Text.Json.Serialization;

namespace delibackend.model;

public class MapBoxApiResponse
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;
    [JsonPropertyName("waypoints")]
    public List<MapBoxWayPoint> WayPoints { get;set;} = [];
    [JsonPropertyName("routes")]
    public List<MapBoxRoute> Routes { get; set; } = [];
    [JsonPropertyName("uuid")]
    public string Uuid { get; set; } = string.Empty;
}

public sealed record MapBoxRoute(
    double Duration,
    double Distance,
    string Weight_Name,
    double Weight
);

public sealed record MapBoxWayPoint(
    string Name,
    double Distance,
    object Metadata,
    string External_Id,
    List<double> Location
);