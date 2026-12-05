using System.Security.Claims;
using delibackend.Repository;
using Microsoft.AspNetCore.SignalR;

namespace delibackend.services.Hubs;

public class LocationHub(IDeliveryService deliveryService) : Hub
{
    private readonly IDeliveryService _deliveryService = deliveryService;

    public async Task JoinDeliveryGroup(string deliveryId)
    {
        string? customerId = Context.GetHttpContext()?.Request.Query["customerId"];
        string? driverId = Context.GetHttpContext()?.Request.Query["driverId"];
        // if (await _deliveryService.AllowToTrackDelivery(userId.ToString(), deliveryId) != true)
            // throw new HubException("You are not allowed to track this delivery.");
        if(await _deliveryService.AllowToJoinDeliveryGroup(customerId,driverId,deliveryId) ?? false)
        {

            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(deliveryId), Context.ConnectionAborted);

            if (!string.IsNullOrWhiteSpace(customerId))
            {
                var location = await _deliveryService.GetLatestDeliveryLocation(deliveryId);
                if (location is { } latestLocation)
                {
                    await Clients.Group(GroupName(deliveryId)).SendAsync("DeliveryLocationUpdated", new
                    {
                        deliveryId,
                        driverId = latestLocation.DriverId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        latitude = latestLocation.Latitude,
                        longitude = latestLocation.Longitude
                    }, Context.ConnectionAborted);
                }
            }
            
        }
        else
        {
            throw new HubException("You are not allowed to track this delivery."); 
        }
    }

    public async Task UpdateLocation(string deliveryId, double latitude, double longitude)
    {
        string? driverId = Context.GetHttpContext()?.Request.Query["driverId"];
        // if (driver == null)
        //     throw new HubException("Only drivers can update delivery locations.");

        try
        {
            if(string.IsNullOrEmpty(driverId) || string.IsNullOrWhiteSpace(driverId) || !(await _deliveryService.AllowToTrackDelivery(driverId,deliveryId) ?? false))
            {
                throw new HubException("You are not allowed to update Tracking location."); 
            }else
            {
            await _deliveryService.UpdateDeliveryLocation(
                deliveryId, driverId, latitude, longitude, Context.ConnectionAborted);

                 await Clients.Group(GroupName(deliveryId)).SendAsync("DeliveryLocationUpdated", new
                {
                    deliveryId,
                    driverId,
                    latitude,
                    longitude
                }, Context.ConnectionAborted);
            }
        }
        catch (ArgumentException)
        {
            throw new HubException("A delivery ID and valid latitude and longitude are required.");
        }
        catch (InvalidOperationException)
        {
            throw new HubException("Location updates require an assigned or in-transit delivery assigned to you.");
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }

    }

    private int GetUserId()
    {
        // Prefer authenticated identity when available. Query IDs support the current
        // unauthenticated app and must be replaced with authentication for trusted identity.
        var userId = Context.User?.Identity?.IsAuthenticated == true
            ? Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            : Context.GetHttpContext()?.Request.Query["userId"].ToString();

        if (!int.TryParse(userId, out var parsedUserId) || parsedUserId <= 0)
            throw new HubException("A valid user ID is required.");

        return parsedUserId;
    }

    private static string GroupName(string deliveryId) => $"delivery-{deliveryId}";
}
