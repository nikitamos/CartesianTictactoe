using Contracts;
using Microsoft.AspNetCore.SignalR;

namespace Server.Hubs;

public class ChatHub : Hub<IChatClient>, IChatHub
{
    public async Task SendMessage(string user, string message)
    {
        await Clients.All.ReceiveMessage(user, message);
    }
}
