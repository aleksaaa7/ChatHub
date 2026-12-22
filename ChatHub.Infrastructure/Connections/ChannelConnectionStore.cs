using System.Security.Cryptography;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Domain.Entities;
using ChatHub.Domain.Enums;
using ChatHub.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace ChatHub.Infrastructure.Connections
{
    public class ChannelConnectionStore : IChannelConnectionStore
    {
        private readonly HubDbContext _db;
        private readonly IDataProtector _protector;

        public ChannelConnectionStore(HubDbContext db, IDataProtectionProvider provider)
        {
            _db = db;
            _protector = provider.CreateProtector("ChatHub.ChannelConnections.v1");
        }

        public async Task<Dictionary<string, string>?> GetSettingsAsync(ChannelType channel)
        {
            var connection = await _db.ChannelConnections
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ChannelType == channel);

            if (connection is null)
                return null;

            try
            {
                var json = _protector.Unprotect(connection.EncryptedSettings);
                return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            }
            catch (CryptographicException)
            {
                
                return null;
            }
        }

        public async Task SaveSettingsAsync(ChannelType channel, Dictionary<string, string> settings)
        {
            var json = JsonSerializer.Serialize(settings);
            var encrypted = _protector.Protect(json);

            var connection = await _db.ChannelConnections
                .FirstOrDefaultAsync(c => c.ChannelType == channel);

            if (connection is null)
            {
                connection = new ChannelConnection { ChannelType = channel };
                _db.ChannelConnections.Add(connection);
            }

            connection.EncryptedSettings = encrypted;
            connection.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
        }

        public async Task<List<ChannelType>> GetConnectedChannelsAsync()
        {
            return await _db.ChannelConnections
                .Select(c => c.ChannelType)
                .ToListAsync();
        }
        public async Task DeleteAsync(ChannelType channel)
        {
            await _db.ChannelConnections
                .Where(c => c.ChannelType == channel)
                .ExecuteDeleteAsync();
        }
    }
}