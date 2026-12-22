using ChatHub.Domain.Enums;

namespace ChatHub.Application.Models;

public record ConnectionStatusDto(
    ChannelType ChannelType,
    string Name,
    string Source,                       
    IReadOnlyList<string> MissingFields,
    string? WebhookUrl,
    IReadOnlyList<ChannelField> Fields);