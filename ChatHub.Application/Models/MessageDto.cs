using ChatHub.Domain.Enums;

namespace ChatHub.Application.Models;

public class MessageDto
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public ChannelType ChannelType { get; set; }
    public MessageDirection Direction { get; set; }
    public string? Text { get; set; }
    public DateTime SentAt { get; set; }
}