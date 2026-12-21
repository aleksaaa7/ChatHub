using ChatHub.Api.Hubs;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using Microsoft.AspNetCore.SignalR;

namespace ChatHub.Api.Realtime;

public class SignalRNotifier : IRealtimeNotifier
{
    private readonly IHubContext<InboxHub> _hubContext;

    public SignalRNotifier(IHubContext<InboxHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task MessageSavedAsync(MessageDto message)
    {
        
        await _hubContext.Clients.All.SendAsync("MessageReceived", message);
    }
}