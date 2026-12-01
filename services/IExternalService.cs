using delibackend.model;
using delibackend.model.DB;

namespace delibackend.services;

public interface IExternalService
{
    Task CreateEvent(DeliveryStatus deliveryStatus,string orderId);
    Task CreateDriverOfferNotification(string orderId, int driverId, int offerId, CancellationToken cancellationToken);
    Task<DeliverySearchMessage?> ReceiveEvent(CancellationToken cancellationToken);
    Task RetryDeliverySearch(string orderId, CancellationToken cancellationToken);
    Task DeleteEvent(string receiptHandle, CancellationToken cancellationToken);
}
