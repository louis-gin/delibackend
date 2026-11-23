using System.Text.Json;
using delibackend.model;
using delibackend.model.DB;
using delibackend.Repository;
using delibackend.services.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace delibackend.services;

public class DeliveryService : IDeliveryService
{
    private readonly IDeliveryRepository _deliveryRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly IHubContext<NotificationHub> _notificationHub;

    public DeliveryService(IDeliveryRepository deliveryRepository,IDriverRepository driverRepository,
    IHubContext<NotificationHub> hubContext)
    {
        _deliveryRepository = deliveryRepository;
        _driverRepository = driverRepository;
        _notificationHub = hubContext;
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

    public async Task MatchDriverAsync(CancellationToken cancellationToken)
    {
        try
        {
            var searchingDriverDeliveries = await _deliveryRepository.GetDeliveryWithStatus(DeliveryStatus.SearchingDriver);

            if(searchingDriverDeliveries == null || searchingDriverDeliveries.Count < 0) return;

            foreach (DeliveryTable item in searchingDriverDeliveries)
            {
                if(item == null || item.OrderId ==null)return;
            DeliveryTable? data = await _deliveryRepository.GetDelivery(item.OrderId);

            if(data == null || data.OrderStatus != DeliveryStatus.SearchingDriver) return;

            var isOfferExist = await _deliveryRepository.CheckDeliveryOfferExist(data.Id,cancellationToken);

            if(isOfferExist ?? false) return;

            var isDeliverExit = await _driverRepository.GetAvailableDriversToOffer(data.Id);

            if(isDeliverExit == null) return;

            var driverOffer = new DriverOfferTable
            {
                DriverId = isDeliverExit.DriverId,
                DeliveryId = data.Id,
                ExpireAt = DateTime.UtcNow,
                OfferStatus = OfferStatus.Pending
            };

            var message = new OutBoxMessageTable
            {
                DriverId = isDeliverExit.DriverId,
                OfferId = data.Id,
                EventType = "DeliveryOfferCreated",
                CreatedAt = DateTime.UtcNow,
                Payload = JsonSerializer.Serialize(new Delivery
                (
                    orderId: data.OrderId,
                    status: data.OrderStatus,
                    Package: new Package(
                        PackageDimension: new Dimension(
                            Length: data.Length,
                            Width: data.Width,
                            Height: data.Height
                        ),
                        PackageType: data.PackageType,
                        PackageWeight: data.PackageWeight
                    ),
                    pickupLocation: new Location
                    (
                        latitude: data.PickupLatitude,
                        longitude: data.PickupLongitude,
                        address: data.PickupAddress,
                        phoneNumber: data.PickupPhoneNumber
                    ),
                    deliveryLocation: new Location
                    (
                        latitude: data.DestinationLatitude,
                        longitude: data.DestinationLongitude,
                        address: data.DestinationAddress,
                        phoneNumber: data.DestinationPhoneNumber
                    ),
                    deliveryInstruction: data.deliveryInstruction
                )
                )
            };

            await _driverRepository.CreateDriverOffer(driverOffer,message);
            }

            
        }
        catch(Exception e)
        {
            
        }
    }

    public async Task NotifyDriverOffer(CancellationToken cancellationToken)
    {
        try
        {
            var messages = await _deliveryRepository.GetDriverOfferWithStatus(OutBoxStatus.Pending);

            if(messages == null || messages.Count <0)return;

            foreach(var message in messages)
            {
                // await _notificationHub.Clients.All.SendAsync("SendMessage",message.DriverId,message.Payload);
                await _notificationHub.Clients.User(message.DriverId.ToString())
                        .SendAsync("SendDriverMessage",message.DriverId.ToString(),message.Payload);
            }
        }
        catch(Exception e)
        {
            Console.WriteLine($"Notify Driver Offer got exception :: {e.Message}");
        }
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