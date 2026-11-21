using delibackend.model;

namespace delibackend.services; 

public interface IDeliveryService
{
    Task<Response?> PlaceDeliveryOrder(Delivery delivery);
    Task<Response?> GetDeliveryOrder(string orderId);
    Task<Response?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus);
    Task StartPendingSearchesAsync(CancellationToken cancellationToken);
}