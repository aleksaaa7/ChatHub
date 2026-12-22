using ChatHub.Domain.Enums;

namespace ChatHub.Application.Interfaces
{
    public interface IChannelSettings
    {
        Task<string?> GetAsync(ChannelType channel, string key);
        Task<string> GetRequiredAsync(ChannelType channel, string key);
    }
}