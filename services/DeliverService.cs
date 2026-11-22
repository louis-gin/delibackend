using delibackend.model;
using delibackend.model.DB;
using delibackend.Repository;

namespace delibackend.services;

public class DeliveryService : IDeliveryService
{
    private readonly IDeliveryRepository _deliveryRepository;

    public DeliveryService(IDeliveryRepository deliveryRepository)
    {
        _deliveryRepository = deliveryRepository;
    }

    public async Task<Response?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus)
    {
        Response? response;

        try
        {
            var deliveries = await _deliveryRepository.GetDeliveryWithStatus(deliveryStatus);

            response = new Response
                {
                    Deliveries = deliveries != null ? [.. deliveries.Select(delivery => new Delivery
                    (
                        orderId : delivery.OrderId,
                        status: (DeliveryStatus)delivery.OrderStatus,
                        pickupLocation : new Location(
                            delivery.PickupLatitude,
                            delivery.PickupLongitude,
                            delivery.PickupAddress,
                            delivery.PickupPhoneNumber
                        ),
                        deliveryLocation : new Location(
                            delivery.DestinationLatitude,
                            delivery.DestinationLongitude,
                            delivery.DestinationAddress,
                            delivery.DestinationPhoneNumber
                        ),
                        deliveryInstruction : delivery.deliveryInstruction,
                        Package : new Package(
                            delivery.PackageType,
                            delivery.PackageWeight,
                            new Dimension(
                                delivery.Length,
                                delivery.Width,
                                delivery.Height
                            )
                        )
                        
                    ))] : [],
                    Message ="Get Delivery Data Success!!",IsSuccess=true
                };
        }
        catch(Exception e)
        {
             response = new Response
                {
                  OrderId = null,
                  Message = e.Message.ToString()  
                };
        }

        return response;
    }

    public async Task<Response?> GetDeliveryOrder(string orderId)
    {
        Response? response;
        try
        {
            var delivery = await _deliveryRepository.GetDelivery(orderId);

             if(delivery != null)
            {
                response = new Response
                {
                    OrderId = delivery.OrderId,
                    Delivery = new Delivery
                    (
                        orderId : delivery.OrderId,
                        status: (DeliveryStatus)delivery.OrderStatus,
                        pickupLocation : new Location(
                            delivery.PickupLatitude,
                            delivery.PickupLongitude,
                            delivery.PickupAddress,
                            delivery.PickupPhoneNumber
                        ),
                        deliveryLocation : new Location(
                            delivery.DestinationLatitude,
                            delivery.DestinationLongitude,
                            delivery.DestinationAddress,
                            delivery.DestinationPhoneNumber
                        ),
                        deliveryInstruction : delivery.deliveryInstruction,
                        Package : new Package(
                            delivery.PackageType,
                            delivery.PackageWeight,
                            new Dimension(
                                delivery.Length,
                                delivery.Width,
                                delivery.Height
                            )
                        )
                        
                    ),
                    Message ="Placed Order success!!",IsSuccess=true
                };
            }
            else
            {
                response = new Response
                {
                  OrderId = null,
                  Message = "Some Service went wrong!"  
                };
            }

        }
        catch(Exception e)
        {
             response = new Response
                {
                  OrderId = null,
                  Message = e.Message.ToString()  
                };
        }

        return response;
    }

    public async Task<Response?> PlaceDeliveryOrder(Delivery delivery)
    {
        Response? response;

        try
        {
            var createdOrder = await _deliveryRepository.CreateDeliveryOrder(delivery);

            if(createdOrder != null)
            {
                response = new Response
                {
                    OrderId = createdOrder.OrderId,Message ="Placed Order success!!",IsSuccess=true
                };
            }
            else
            {
                response = new Response
                {
                  OrderId = null,
                  Message = "Some Service went wrong!"  
                };
            }
        }
        catch(Exception e)
        {
             response = new Response
                {
                  OrderId = null,
                  Message = e.Message.ToString()  
                };
        }

        return response;
    }

    public async Task StartPendingSearchesAsync(CancellationToken cancellationToken)
    {
        var result = await _deliveryRepository.GetDeliveryWithStatus(DeliveryStatus.PlacedOrder);

        if(result != null && result.Count > 0)
        {
            var item = result.First();

            if(item != null)
            {
                Delivery delivery = new
                (
                    orderId: item.OrderId,
                    deliveryInstruction: null,
                    pickupLocation: null,
                    deliveryLocation: null,
                    status: DeliveryStatus.SearchingDriver,
                    Package: null
                );

                var editResult = await _deliveryRepository.EditDeliveryOrder(delivery);
            }
        }
    }
}