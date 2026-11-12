using delibackend.model;

namespace delibackend.services;

public interface ILocationCoordinatorService
{
    Task<MapBoxApiResponse?> CalculateDrivingDistance(Delivery delivery);
}