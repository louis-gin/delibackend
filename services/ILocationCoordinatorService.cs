using delibackend.model;

namespace delibackend.services;

public interface ILocationCoordinatorService
{
    Task<String> CalculateDrivingDistance(Delivery delivery);
}