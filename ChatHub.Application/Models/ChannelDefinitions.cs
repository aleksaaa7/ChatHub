using ChatHub.Domain.Enums;

namespace ChatHub.Application.Models;

public record ChannelField(string Key, bool Required, bool Secret);

public record ChannelDefinition(ChannelType ChannelType, string WebhookPath, IReadOnlyList<ChannelField> Fields);

public static class ChannelDefinitions
{
    public static readonly IReadOnlyList<ChannelDefinition> All =
    [
        new(ChannelType.Telegram, "api/webhooks/telegram",
        [
            new("BotToken", true, true),
            new("WebhookSecret", false, true)
        ]),
        new(ChannelType.WhatsApp, "api/webhooks/whatsapp",
        [
            new("AccessToken", true, true),
            new("PhoneNumberId", true, false),
            new("VerifyToken", true, true),
            new("ApiVersion", false, false)
        ]),
        new(ChannelType.Messenger, "api/webhooks/messenger",
        [
            new("PageAccessToken", true, true),
            new("PageId", true, false),
            new("VerifyToken", true, true),
            new("ApiVersion", false, false)
        ]),
        new(ChannelType.Instagram, "api/webhooks/instagram",
        [
            new("AccessToken", true, true),
            new("AccountId", true, false),
            new("VerifyToken", true, true),
            new("ApiVersion", false, false)
        ]),
        new(ChannelType.Viber, "api/webhooks/viber",
        [
            new("AuthToken", true, true),
            new("BotName", false, false)
        ])
    ];

    public static ChannelDefinition? Find(ChannelType channel) =>
        All.FirstOrDefault(d => d.ChannelType == channel);
}