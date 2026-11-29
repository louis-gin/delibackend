using delibackend.model.DB;

namespace delibackend.services;

public interface IExternalService
{
    Task CreateEvent(DeliveryStatus deliveryStatus,string orderId);
    Task ReceiveEvent();
}