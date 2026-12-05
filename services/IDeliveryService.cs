using delibackend.model;
using delibackend.model.DB;

namespace delibackend.services; 

public interface IDeliveryService
{
    Task<Response?> PlaceDeliveryOrder(Delivery delivery);
    Task<Response?> GetDeliveryOrder(string orderId);
    Task<Response?> AcceptDeliveryOrderOffer(DriverOffer driverOffer);
    Task<Response> RejectDeliveryOffer(DriverOffer driverOffer);
    Task<Response> CancelDelivery(string deliveryId,int customerId);
    Task<Response?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus,int driverId);
    Task<Response?> GetDriverActiveDelivery(int driverId);
    Task<Response?> GetDriverDeliveryHistory(int driverId);
    Task<Response?> GetDriverDeliveryHistoryById(string deliveryId, int driverId);
    Task<Response?> MarkDeliveryPickup(string deliveryId, int driverId);
    Task<Response?> MarkDeliveryInTrasit(string delvieryId, int driverId);
    Task<Response?> MarkDelieryDelivered(string deliveryId, int driverId);
    Task<Response?> MarkDeliveryCancel(string deliveryId, int driverId);
    Task<bool?> AllowToJoinDeliveryGroup(string? customerId, string? driverId, string deliveryId);
    Task<bool?> AllowToTrackDelivery(string? driverId, string deliveryId);
    Task<(int DriverId, double Latitude, double Longitude)?> GetLatestDeliveryLocation(string deliveryId);
    Task UpdateDeliveryLocation(string delvieryId, string driverId, double latitude,double longitude,CancellationToken cancellationToken);
    Task StartPendingSearchesAsync(CancellationToken cancellationToken);
    Task MatchDriverAsync(CancellationToken cancellationToken);
    Task<DispatchStatus> MatchDriverAsync(string orderId, CancellationToken cancellationToken);
    Task NotifyDriverOffer(CancellationToken cancellationToken);
    Task MarkExpireDeliveryOfferAsExpired(CancellationToken cancellationToken);
}
