using ChatHub.Domain.Enums;

namespace ChatHub.Application.Interfaces
{
    public interface IChannelConnectionStore
    {
        Task<Dictionary<string, string>?> GetSettingsAsync(ChannelType channel);
        Task SaveSettingsAsync(ChannelType channel, Dictionary<string, string> settings);
        Task<List<ChannelType>> GetConnectedChannelsAsync();
        Task DeleteAsync(ChannelType channel);
    }
}