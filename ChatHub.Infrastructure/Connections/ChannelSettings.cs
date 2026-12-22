using ChatHub.Application.Interfaces;
using ChatHub.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace ChatHub.Infrastructure.Connections
{
    public class ChannelSettings : IChannelSettings
    {
        private readonly IChannelConnectionStore _store;
        private readonly IConfiguration _config;
        private readonly Dictionary<ChannelType, Dictionary<string, string>?> _cache = new();

        public ChannelSettings(IChannelConnectionStore store, IConfiguration config)
        {
            _store = store;
            _config = config;
        }

        public async Task<string?> GetAsync(ChannelType channel, string key)
        {
            if (!_cache.TryGetValue(channel, out var settings))
            {
                settings = await _store.GetSettingsAsync(channel);
                _cache[channel] = settings;
            }

            if (settings is not null
                && settings.TryGetValue(key, out var value)
                && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return _config[$"{channel}:{key}"];
        }

        public async Task<string> GetRequiredAsync(ChannelType channel, string key)
        {
            var value = await GetAsync(channel, key);

            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Kanal {channel} nije povezan (nedostaje {key}).");

            return value;
        }
    }
}