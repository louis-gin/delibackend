namespace delibackend.Configurations;

public class MapBoxApiSetting
{
    public const string SectionName = "mapbox_api";
    public string Accesstoken {get;set;} = string.Empty;
    public string Url { get; set; } = string.Empty;
}