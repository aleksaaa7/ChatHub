using ChatHub.Application.Models;

namespace ChatHub.Application.Interfaces;

public interface IRealtimeNotifier
{
    Task MessageSavedAsync(MessageDto message);
}