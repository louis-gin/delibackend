using System.Text.Json;
using delibackend.model;
using delibackend.model.DB;
using delibackend.Repository;
using delibackend.services.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace delibackend.services;

public class DeliveryService(IDeliveryRepository deliveryRepository, IDriverRepository driverRepository,
IHubContext<NotificationHub> hubContext, IExternalService externalService, IConfiguration configuration) : IDeliveryService
{
    private readonly IDeliveryRepository _deliveryRepository = deliveryRepository;
    private readonly IDriverRepository _driverRepository = driverRepository;
    private readonly IHubContext<NotificationHub> _notificationHub = hubContext;
    private readonly IExternalService _externalservice = externalService;
    private readonly IConfiguration _configuration = configuration;

    public async Task<Response?> AcceptDeliveryOrderOffer(DriverOffer driverOffer)
    {
        if (driverOffer == null || driverOffer.OfferId <= 0 ||
            driverOffer.DriverId <= 0 || String.IsNullOrEmpty(driverOffer.OrderId))
        {
            return new Response { IsSuccess = false, Message = "Invalid delivery offer." };
        }

        Response? response;

        try
        {

             DeliveryTable? delivery = await _deliveryRepository.GetDelivery(driverOffer.OrderId);
            // check order status
            if(delivery == null || delivery.OrderStatus != DeliveryStatus.SearchingDriver || delivery.DriverId.HasValue)
            {
                 response = new Response
                {
                    IsSuccess = false,
                    Message = "Offer already confirm by another driver!"
                };

                return response;
            }

            //get driveroffer
            DriverOfferTable? offer = await _driverRepository.GetAssignedDriverOffer(
                offerId: driverOffer.OfferId,
                driverId: driverOffer.DriverId,
                orderId: delivery.Id
            );
            // check offer status & expire time
            if(offer == null || offer.OfferStatus != OfferStatus.Pending
            || !offer.ExpireAt.HasValue || offer.ExpireAt.Value <= DateTime.UtcNow)
            {
                response = new Response
                {
                    IsSuccess = false,
                    Message = "No offer found!"
                };

                return response;
            }

            // The repository matches all three IDs and includes the related delivery.
           

            // Check availability and existing active deliveries
            if(!await _driverRepository.CheckDriverCanAcceptOffer(driverOffer.DriverId))
            {
                 response = new Response
                {
                    IsSuccess = false,
                    Message = "Multi Offer cannot be accepted!"
                };

                return response;
            }


            // Recheck eligibility and persist the offer, delivery and driver atomically.
            bool accepted = await _driverRepository.AcceptDriverOffer(
                offer.Id, offer.DriverId, offer.DeliveryId);

            response = new Response
            {
                IsSuccess = accepted,
                OrderId = accepted ? delivery.OrderId : null,
                Message = accepted
                    ? "Delivery offer accepted successfully."
                    : "Offer can no longer be accepted."
            };

        }
        catch(Exception)
        {
             response = new Response
                {
                    IsSuccess = false,
                    Message = "Unable to accept delivery offer. Please try again."
                };

        }
        return response;

    }

    public async Task<bool?> AllowToJoinDeliveryGroup(string? customerId, string? driverId, string deliveryId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) ||
            (customerId is null) == (driverId is null) ||
            !int.TryParse(customerId ?? driverId, out var participantId) || participantId <= 0)
            return false;

        var delivery = await _deliveryRepository.GetDelivery(deliveryId);
        if (delivery == null || delivery.OrderStatus is not
            (DeliveryStatus.Assigned or DeliveryStatus.PickedUp or DeliveryStatus.InTransit))
            return false;

        if (customerId is not null)
            return delivery.CustomerUserId == participantId;

        if (delivery.DriverId != participantId)
            return false;

        var driver = await _driverRepository.GetDriver(participantId);
        return driver != null;
    }

    public Task<bool?> AllowToTrackDelivery(string? driverId, string deliveryId)
    {
        // Tracking and group membership require the same participant and delivery checks.
        return AllowToJoinDeliveryGroup(null, driverId, deliveryId);
    }

    public async Task<(int DriverId, double Latitude, double Longitude)?> GetLatestDeliveryLocation(string deliveryId)
    {
        var delivery = await _deliveryRepository.GetDelivery(deliveryId);
        if (delivery?.DriverId is not int driverId || delivery.OrderStatus is not
            (DeliveryStatus.Assigned or DeliveryStatus.PickedUp or DeliveryStatus.InTransit))
            return null;

        var driver = await _driverRepository.GetDriver(driverId);
        if (driver?.Latitude is not double latitude || driver.Longitude is not double longitude ||
            !double.IsFinite(latitude) || latitude < -90 || latitude > 90 ||
            !double.IsFinite(longitude) || longitude < -180 || longitude > 180)
            return null;

        return (driverId, latitude, longitude);
    }

    public async Task<Response> CancelDelivery(string deliveryId,int parsedCustomerId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) ||
            // !int.TryParse(customerId, out var parsedCustomerId) || 
            parsedCustomerId <= 0)
            return new Response { IsSuccess = false, Message = "Invalid delivery or customer ID." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(deliveryId);
            if (delivery == null)
                return new Response { IsSuccess = false, Message = "Delivery not found." };

            if (delivery.CustomerUserId != parsedCustomerId)
                return new Response { IsSuccess = false, Message = "Delivery does not belong to this customer." };

            if (delivery.OrderStatus is not (DeliveryStatus.PlacedOrder or DeliveryStatus.SearchingDriver or
                DeliveryStatus.Assigned or DeliveryStatus.PickedUp or DeliveryStatus.InTransit))
                return new Response { IsSuccess = false, Message = "Delivery is no longer cancellable." };

            var returning = delivery.OrderStatus is DeliveryStatus.PickedUp or DeliveryStatus.InTransit;
            var cancelled = await _deliveryRepository.CancelDelivery(delivery, parsedCustomerId);
            return new Response
            {
                IsSuccess = cancelled,
                OrderId = cancelled ? delivery.OrderId : null,
                Message = !cancelled
                    ? "Delivery changed and could not be cancelled. Please try again."
                    : returning ? "Delivery marked as returning." : "Delivery cancelled successfully."
            };
        }
        catch (Exception)
        {
            return new Response { IsSuccess = false, Message = "Unable to cancel delivery. Please try again." };
        }
    }

    public async Task<Response?> GetDeliveriesWithStatus(DeliveryStatus deliveryStatus,int driverId)
    {
        Response? response;

        try
        {
            var deliveries = await _deliveryRepository.GetDeliveryWithStatus(deliveryStatus,driverId);

            response = new Response
                {
                    Deliveries = deliveries != null ? [.. deliveries.Select(delivery => new Delivery
                    (
                        orderId : delivery.OrderId,
                        status: delivery.OrderStatus,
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
                        package : new Package(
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
                        package : new Package(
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

    public async Task<Response?> MarkDelieryDelivered(string deliveryId, int driverId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) || driverId <= 0)
            return new Response { IsSuccess = false, Message = "Invalid delivery or driver ID." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(deliveryId);
            if (delivery == null)
                return new Response { IsSuccess = false, Message = "Delivery not found." };

            var driver = await _driverRepository.GetDriver(driverId);
            if (driver == null)
                return new Response { IsSuccess = false, Message = "Driver not found." };

            if (delivery.DriverId != driverId)
                return new Response { IsSuccess = false, Message = "Delivery is not assigned to this driver." };

            if (delivery.OrderStatus != DeliveryStatus.InTransit)
                return new Response { IsSuccess = false, Message = "Only in-transit deliveries can be marked as delivered." };

            var delivered = await _deliveryRepository.MarkDeliveryDelivered(delivery.Id, driverId);
            return new Response
            {
                IsSuccess = delivered,
                OrderId = delivered ? delivery.OrderId : null,
                Message = delivered
                    ? "Delivery completed successfully."
                    : "Delivery can no longer be marked as delivered."
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to mark delivery as delivered. Please try again."
            };
        }
    }

    public async Task<Response?> MarkDeliveryCancel(string deliveryId, int driverId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) || driverId <= 0)
            return new Response { IsSuccess = false, Message = "Invalid delivery or driver ID." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(deliveryId);
            if (delivery == null)
                return new Response { IsSuccess = false, Message = "Delivery not found." };

            var driver = await _driverRepository.GetDriver(driverId);
            if (driver == null)
                return new Response { IsSuccess = false, Message = "Driver not found." };

            if (delivery.DriverId != driverId)
                return new Response { IsSuccess = false, Message = "Delivery is not assigned to this driver." };

            if (delivery.OrderStatus != DeliveryStatus.Returning)
                return new Response { IsSuccess = false, Message = "Only returning deliveries can be marked as cancelled." };

            var cancelled = await _deliveryRepository.MarkDeliveryCancel(delivery.Id, driverId);
            return new Response
            {
                IsSuccess = cancelled,
                OrderId = cancelled ? delivery.OrderId : null,
                Message = cancelled
                    ? "Delivery cancelled successfully."
                    : "Delivery can no longer be marked as cancelled."
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to mark delivery as cancelled. Please try again."
            };
        }
    }

    public async Task<Response?> MarkDeliveryInTrasit(string delvieryId, int driverId)
    {
        if (string.IsNullOrWhiteSpace(delvieryId) || driverId <= 0)
            return new Response { IsSuccess = false, Message = "Invalid delivery or driver ID." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(delvieryId);
            if (delivery == null)
                return new Response { IsSuccess = false, Message = "Delivery not found." };

            var driver = await _driverRepository.GetDriver(driverId);
            if (driver == null)
                return new Response { IsSuccess = false, Message = "Driver not found." };

            if (delivery.DriverId != driverId)
                return new Response { IsSuccess = false, Message = "Delivery is not assigned to this driver." };

            if (delivery.OrderStatus != DeliveryStatus.PickedUp)
                return new Response { IsSuccess = false, Message = "Only picked-up deliveries can be marked as in transit." };

            var inTransit = await _deliveryRepository.MarkDeliveryInTransit(delivery.Id, driverId);
            return new Response
            {
                IsSuccess = inTransit,
                OrderId = inTransit ? delivery.OrderId : null,
                Message = inTransit
                    ? "Delivery marked as in transit successfully."
                    : "Delivery can no longer be marked as in transit."
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to mark delivery as in transit. Please try again."
            };
        }
    }

    public async Task<Response?> MarkDeliveryPickup(string deliveryId, int driverId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) || driverId <= 0)
            return new Response { IsSuccess = false, Message = "Invalid delivery or driver ID." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(deliveryId);
            if (delivery == null)
                return new Response { IsSuccess = false, Message = "Delivery not found." };

            var driver = await _driverRepository.GetDriver(driverId);
            if (driver == null)
                return new Response { IsSuccess = false, Message = "Driver not found." };

            if (delivery.DriverId != driverId)
                return new Response { IsSuccess = false, Message = "Delivery is not assigned to this driver." };

            if (delivery.OrderStatus != DeliveryStatus.Assigned)
                return new Response { IsSuccess = false, Message = "Only assigned deliveries can be picked up." };

            // Accepting an offer reserves the driver by setting IsAvailable to false.
            // if (driver.IsAvailable)
            //     return new Response { IsSuccess = false, Message = "Driver is not reserved for this delivery." };

            var pickedUp = await _deliveryRepository.MarkDeliveryPickup(delivery.Id, driverId);
            return new Response
            {
                IsSuccess = pickedUp,
                OrderId = pickedUp ? delivery.OrderId : null,
                Message = pickedUp
                    ? "Delivery picked up successfully."
                    : "Delivery can no longer be picked up."
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to mark delivery as picked up. Please try again."
            };
        }
    }

    public Task MarkExpireDeliveryOfferAsExpired(CancellationToken cancellationToken)
    {
        return _driverRepository.MarkExpiredDriverOffers(DateTime.UtcNow, cancellationToken);
    }

    public async Task MatchDriverAsync(CancellationToken cancellationToken)
    {
        var deliveries = await _deliveryRepository.GetDeliveriesWithStatus(DeliveryStatus.SearchingDriver);
        foreach (var delivery in deliveries ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(delivery.OrderId))
                await MatchDriverAsync(delivery.OrderId, cancellationToken);
        }
    }

    public async Task<DispatchStatus> MatchDriverAsync(string orderId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var data = await _deliveryRepository.GetDelivery(orderId);
        if (data == null || data.OrderStatus != DeliveryStatus.SearchingDriver || data.DriverId.HasValue)
            return DispatchStatus.NotSearchingDriver;

        if (await _deliveryRepository.CheckDeliveryOfferExist(data.Id, cancellationToken) == true)
            return DispatchStatus.WaitingOffer;

        await _deliveryRepository.StartDeliverySearch(orderId, cancellationToken);
        if (await _deliveryRepository.ExpireDeliverySearch(orderId, cancellationToken))
            return DispatchStatus.NotSearchingDriver;

        // Only select available drivers without active deliveries or unexpired pending offers.
        // CreateDriverOffer rechecks eligibility under a driver lock before saving.
        var driver = await _driverRepository.GetAvailableDriversToOffer(data.Id);
        if (driver == null)
            return DispatchStatus.NoDriverFound;

        var driverOffer = new DriverOfferTable
        {
            DriverId = driver.DriverId,
            DeliveryId = data.Id,
            ExpireAt = DateTime.UtcNow.AddSeconds(_configuration.GetValue<double>("AppConfig:DeliveryDriverOfferProcessExpireTimeInSec")),
            OfferStatus = OfferStatus.Pending
        };

        var message = new OutBoxMessageTable
        {
            DriverId = driver.DriverId,
            EventType = "DeliveryOfferCreated",
            CreatedAt = DateTime.UtcNow,
            Payload = JsonSerializer.Serialize(new Delivery
            (
                orderId: data.OrderId,
                status: data.OrderStatus,
                package: new Package(
                    packageDimension: new Dimension(
                        length: data.Length,
                        width: data.Width,
                        height: data.Height
                    ),
                    packageType: data.PackageType,
                    packageWeight: data.PackageWeight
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

        cancellationToken.ThrowIfCancellationRequested();
        if (await _driverRepository.CreateDriverOffer(driverOffer, message))
        {
            try
            {
                await _externalservice.CreateDriverOfferNotification(orderId, driver.DriverId,
                    driverOffer.Id, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // The committed outbox record remains pending for the notification worker's fallback poll.
                Console.WriteLine($"Driver offer {driverOffer.Id} SNS notification publish failed; " +
                    $"the pending outbox will be processed on a fallback poll. {ex.Message}");
            }

            return DispatchStatus.WaitingOffer;
        }

        data = await _deliveryRepository.GetDelivery(orderId);
        return data?.OrderStatus == DeliveryStatus.SearchingDriver && !data.DriverId.HasValue
            ? await _deliveryRepository.CheckDeliveryOfferExist(data.Id, cancellationToken) == true
                ? DispatchStatus.WaitingOffer
                : DispatchStatus.NoDriverFound
            : DispatchStatus.NotSearchingDriver;
    }

    public async Task NotifyDriverOffer(CancellationToken cancellationToken)
    {
        try
        {
            var messages = await _deliveryRepository.GetDriverOfferWithStatus(OutBoxStatus.Pending, cancellationToken);

            if(messages == null || messages.Count == 0)return;

            foreach(var message in messages)
            {
                await _notificationHub.Clients.User(message.DriverId.ToString())
                        .SendAsync("SendDriverMessage",message.DriverId.ToString(),message.OfferId.ToString(),message.Payload,cancellationToken);
                
                await _deliveryRepository.MarkDriverOfferMessageProcessed(message.Id, cancellationToken);
            }
        }
        catch(OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch(Exception e)
        {
            Console.WriteLine($"Notify Driver Offer got exception :: {e.Message}");
            throw;
        }
    }

    public async Task<Response?> PlaceDeliveryOrder(Delivery delivery)
    {
        Response? response;

        try
        {
            var createdOrder = await _deliveryRepository.CreateDeliveryOrder(delivery);

            if(createdOrder != null && createdOrder.OrderStatus == DeliveryStatus.PlacedOrder)
            {

                await _externalservice.CreateEvent(DeliveryStatus.PlacedOrder, JsonSerializer.Serialize(new { orderId = createdOrder.OrderId }));
                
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

    public async Task<Response> RejectDeliveryOffer(DriverOffer driverOffer)
    {
        if (driverOffer == null || driverOffer.OfferId <= 0 || driverOffer.DriverId <= 0 ||
            string.IsNullOrWhiteSpace(driverOffer.OrderId))
            return new Response { IsSuccess = false, Message = "Invalid delivery offer." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(driverOffer.OrderId);
            if (delivery == null || delivery.OrderStatus != DeliveryStatus.SearchingDriver ||
                delivery.DriverId.HasValue)
                return new Response { IsSuccess = false, Message = "Delivery is no longer searching for a driver." };

            var offer = await _driverRepository.GetAssignedDriverOffer(
                driverOffer.OfferId, driverOffer.DriverId, delivery.Id);
            if (offer == null || offer.OfferStatus != OfferStatus.Pending ||
                !offer.ExpireAt.HasValue || offer.ExpireAt.Value <= DateTime.UtcNow)
                return new Response { IsSuccess = false, Message = "No active delivery offer found." };

            if (!await _driverRepository.RejectDriverOffer(offer.Id, offer.DriverId, delivery.Id))
                return new Response { IsSuccess = false, Message = "Offer can no longer be rejected." };
        }
        catch (Exception)
        {
            return new Response { IsSuccess = false, Message = "Unable to reject delivery offer. Please try again." };
        }

        try
        {
            // Keep the delivery searching and preserve its original search deadline.
            await _externalservice.CreateEvent(DeliveryStatus.PlacedOrder,
                JsonSerializer.Serialize(new { orderId = driverOffer.OrderId }));
        }
        catch (Exception ex)
        {
            // Rejection is already committed; the retry worker recovers rejected offers.
            Console.WriteLine($"Delivery {driverOffer.OrderId} search event publish failed; " +
                $"the retry worker will recover it. {ex.Message}");
        }

        return new Response
        {
            IsSuccess = true,
            OrderId = driverOffer.OrderId,
            Message = "Delivery offer rejected successfully."
        };
    }

    public async Task StartPendingSearchesAsync(CancellationToken cancellationToken)
    {
        var result = await _deliveryRepository.GetDeliveriesWithStatus(DeliveryStatus.PlacedOrder);

        if(result != null && result.Count > 0)
        {
            var item = result.First();

            if(!string.IsNullOrWhiteSpace(item?.OrderId))
            {
                // Recheck status in the update so a concurrent cancellation stays cancelled.
                await _deliveryRepository.StartDeliverySearch(item.OrderId, cancellationToken);
            }
        }
    }

    public async Task UpdateDeliveryLocation(string delvieryId, string driverId, double latitude, double longitude, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(delvieryId))
            throw new ArgumentException("Delivery ID is required.", nameof(delvieryId));

        if (!int.TryParse(driverId, out var parsedDriverId) || parsedDriverId <= 0)
            throw new ArgumentException("A valid driver ID is required.", nameof(driverId));

        if (!double.IsFinite(latitude) || latitude < -90 || latitude > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");

        if (!double.IsFinite(longitude) || longitude < -180 || longitude > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");

        var updated = await _driverRepository.UpdateDeliveryLocation(
            delvieryId, parsedDriverId, latitude, longitude, cancellationToken);

        if (!updated)
            throw new InvalidOperationException(
                "Location can only be updated by the assigned driver while the delivery is assigned or in transit.");
        }
        catch(Exception ex)
        {
            Console.WriteLine($"location update exception :: ${ex.Message}");
            return;
        }
    }

    public async Task<Response?> GetDriverDeliveryHistory(int driverId)
    {
        if ( driverId <= 0)
            return new Response { IsSuccess = false, Message = "A valid driver ID is required." };

        try
        {
            var deliveries = await _deliveryRepository.GetDriverDeliveryHistory(driverId);

            return new Response
            {
                IsSuccess = true,
                Message = "Delivery history retrieved successfully.",
                Deliveries = [.. deliveries.Select(delivery => new Delivery(
                    orderId: delivery.OrderId,
                    status: delivery.OrderStatus,
                    pickupLocation: new Location(
                        delivery.PickupLatitude,
                        delivery.PickupLongitude,
                        delivery.PickupAddress,
                        delivery.PickupPhoneNumber),
                    deliveryLocation: new Location(
                        delivery.DestinationLatitude,
                        delivery.DestinationLongitude,
                        delivery.DestinationAddress,
                        delivery.DestinationPhoneNumber),
                    deliveryInstruction: delivery.deliveryInstruction,
                    package: new Package(
                        delivery.PackageType,
                        delivery.PackageWeight,
                        new Dimension(delivery.Length, delivery.Width, delivery.Height))
                ))]
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to retrieve delivery history. Please try again."
            };
        }
    }

    public async Task<Response?> GetDriverDeliveryHistoryById(string deliveryId, int driverId)
    {
        if (string.IsNullOrWhiteSpace(deliveryId) || driverId <= 0)
            return new Response { IsSuccess = false, Message = "A valid delivery ID and driver ID are required." };

        try
        {
            var delivery = await _deliveryRepository.GetDelivery(deliveryId);
            if (delivery == null || delivery.DriverId != driverId ||
                delivery.OrderStatus is not (DeliveryStatus.Cancelled or DeliveryStatus.Delivered))
                return new Response { IsSuccess = false, Message = "Delivery history not found." };

            return new Response
            {
                IsSuccess = true,
                OrderId = delivery.OrderId,
                Message = "Delivery history retrieved successfully.",
                Delivery = new Delivery(
                    orderId: delivery.OrderId,
                    status: delivery.OrderStatus,
                    pickupLocation: new Location(
                        delivery.PickupLatitude,
                        delivery.PickupLongitude,
                        delivery.PickupAddress ?? string.Empty,
                        delivery.PickupPhoneNumber ?? string.Empty),
                    deliveryLocation: new Location(
                        delivery.DestinationLatitude,
                        delivery.DestinationLongitude,
                        delivery.DestinationAddress ?? string.Empty,
                        delivery.DestinationPhoneNumber ?? string.Empty),
                    deliveryInstruction: delivery.deliveryInstruction,
                    package: new Package(
                        delivery.PackageType,
                        delivery.PackageWeight,
                        new Dimension(delivery.Length, delivery.Width, delivery.Height)))
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to retrieve delivery history. Please try again."
            };
        }
    }

    public async Task<Response?> GetDriverActiveDelivery(int driverId)
    {
        if (driverId <= 0)
            return new Response { IsSuccess = false, Message = "A valid driver ID is required." };

        try
        {
            var deliveries = await _deliveryRepository.GetDriverActiveDelivery(driverId);

            return new Response
            {
                IsSuccess = true,
                Message = "Active deliveries retrieved successfully.",
                Deliveries = [.. deliveries.Select(delivery => new Delivery(
                    orderId: delivery.OrderId,
                    status: delivery.OrderStatus,
                    pickupLocation: new Location(
                        delivery.PickupLatitude,
                        delivery.PickupLongitude,
                        delivery.PickupAddress ?? string.Empty,
                        delivery.PickupPhoneNumber ?? string.Empty),
                    deliveryLocation: new Location(
                        delivery.DestinationLatitude,
                        delivery.DestinationLongitude,
                        delivery.DestinationAddress ?? string.Empty,
                        delivery.DestinationPhoneNumber ?? string.Empty),
                    deliveryInstruction: delivery.deliveryInstruction,
                    package: new Package(
                        delivery.PackageType,
                        delivery.PackageWeight,
                        new Dimension(delivery.Length, delivery.Width, delivery.Height))
                ))]
            };
        }
        catch (Exception)
        {
            return new Response
            {
                IsSuccess = false,
                Message = "Unable to retrieve active deliveries. Please try again."
            };
        }
    }
}
