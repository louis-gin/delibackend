using delibackend.common;
using delibackend.model;
using Microsoft.Extensions.Options;

namespace delibackend.services;

public class LocationCoordinatorService : ILocationCoordinatorService
{
    private readonly MapBoxApiSetting mapBoxApiSetting;

    public LocationCoordinatorService(IOptions<MapBoxApiSetting> options)
    {
        mapBoxApiSetting = options.Value;
    }
    public Task<string> CalculateDrivingDistance(Delivery delivery)
    {
        throw new NotImplementedException();
    }
}