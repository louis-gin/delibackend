using Microsoft.AspNetCore.SignalR;

namespace delibackend.services.Hubs;

public class NotificationHub : Hub
{
    public async Task SendMessage(string user, string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", user, message);
        }

    public async Task JoinDriverGroup(string driverId)
    {
        await Groups.AddToGroupAsync(
            Context.ConnectionId,$"driver-{driverId}"
        );
    }

    public async Task SendDriverMessage(string driverId,string offerId,string message)
    {
        await Clients.User(driverId)
            .SendAsync("SendDriverMessage",Context.UserIdentifier,offerId,message);
    }
}