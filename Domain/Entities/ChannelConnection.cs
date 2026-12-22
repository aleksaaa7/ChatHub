using ChatHub.Domain.Enums;

namespace ChatHub.Domain.Entities
{
    public class ChannelConnection
    {
        public int Id { get; set; }
        public ChannelType ChannelType { get; set; }
        public string EncryptedSettings { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
    }
}