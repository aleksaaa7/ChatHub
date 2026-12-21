using ChatHub.Domain.Enums;

namespace ChatHub.Application.Models;

public class ConversationSummaryDto
{
    public int Id { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public ChannelType ChannelType { get; set; }
    public string? LastMessageText { get; set; }
    public DateTime LastMessageAt { get; set; }
}