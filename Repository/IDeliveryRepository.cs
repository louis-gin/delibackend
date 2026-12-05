using delibackend.model;
using delibackend.model.DB;

namespace delibackend.Repository;

public interface IDeliveryRepository
{
    Task<DeliveryTable?> CreateDeliveryOrder(Delivery delivery);
    Task<DeliveryTable?> EditDeliveryOrder(Delivery delivery);
    Task<DeliveryTable?> GetDelivery(string orderId);
    Task<List<DeliveryTable>> GetDriverDeliveryHistory(int driverId);
    Task<List<DeliveryTable>> GetDriverActiveDelivery(int driverId);
    Task StartDeliverySearch(string orderId, CancellationToken cancellationToken);
    Task<bool> ExpireDeliverySearch(string orderId, CancellationToken cancellationToken);
    Task<List<DeliveryTable>> GetDeliveriesNeedingOfferRetry(CancellationToken cancellationToken);
    Task<bool> MarkDeliveryPickup(int deliveryId, int driverId);
    Task<bool> MarkDeliveryInTransit(int deliveryId, int driverId);
    Task<bool> MarkDeliveryDelivered(int deliveryId, int driverId);
    Task<bool> MarkDeliveryCancel(int deliveryId, int driverId);
    Task<bool> CancelDelivery(DeliveryTable delivery, int customerId);
    Task<List<DeliveryTable>?> GetDeliveryWithStatus(DeliveryStatus deliveryStatus,int driverId);
    Task<List<DeliveryTable>?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus);
    Task<bool?> CheckDeliveryOfferExist(int orderId,CancellationToken cancellationToken);
    Task<List<OutBoxMessageTable>?> GetDriverOfferWithStatus(OutBoxStatus status, CancellationToken cancellationToken = default);
    Task MarkDriverOfferMessageProcessed(int messageId, CancellationToken cancellationToken);
}
