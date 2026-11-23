using delibackend.model;
using delibackend.model.DB;

namespace delibackend.Repository;

public interface IDeliveryRepository
{
    Task<DeliveryTable?> CreateDeliveryOrder(Delivery delivery);
    Task<DeliveryTable?> EditDeliveryOrder(Delivery delivery);
    Task<DeliveryTable?> GetDelivery(string orderId);
    Task<List<DeliveryTable>?> GetDeliveryWithStatus(DeliveryStatus deliveryStatus);
    Task<bool?> CheckDeliveryOfferExist(int orderId,CancellationToken cancellationToken);
    Task<List<OutBoxMessageTable>?> GetDriverOfferWithStatus(OutBoxStatus status);
}