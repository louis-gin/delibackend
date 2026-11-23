using Microsoft.AspNetCore.SignalR;

namespace delibackend.services.Hubs;

public class DriverUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        
        var driverId = connection.GetHttpContext()?
            .Request.Query["driverId"].ToString();

        return string.IsNullOrWhiteSpace(driverId) ? null : driverId;
    }
}