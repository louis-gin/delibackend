using delibackend.model;
using delibackend.model.DB;

namespace delibackend.services; 

public interface IDeliveryService
{
    Task<Response?> PlaceDeliveryOrder(Delivery delivery);
    Task<Response?> GetDeliveryOrder(string orderId);
    Task<Response?> AcceptDeliveryOrderOffer(DriverOffer driverOffer);
    Task<Response?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus,int driverId);
    Task StartPendingSearchesAsync(CancellationToken cancellationToken);
    Task MatchDriverAsync(CancellationToken cancellationToken);
    Task NotifyDriverOffer(CancellationToken cancellationToken);
    Task MarkExpireDeliveryOfferAsExpired(CancellationToken cancellationToken);
}