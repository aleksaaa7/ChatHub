using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;

namespace ChatHub.Infrastructure.Channels.Messenger;

public class MessengerAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IChannelSettings _settings;

    public MessengerAdapter(HttpClient httpClient, IChannelSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    public ChannelType ChannelType => ChannelType.Messenger;

    // Prijem: Messenger JSON -> lista IncomingMessage
    public IReadOnlyList<IncomingMessage> ParseWebhook(string payload)
    {
        var webhook = JsonSerializer.Deserialize<MessengerWebhook>(payload);
        var result = new List<IncomingMessage>();

        // "page" = Messenger (Instagram salje "instagram")
        if (webhook is null || webhook.Object != "page")
        {
            return result;
        }

        foreach (var entry in webhook.Entry)
        {
            foreach (var evt in entry.Messaging)
            {
                if (evt.Message is null || evt.Message.IsEcho || evt.Sender is null)
                {
                    continue;
                }

                result.Add(new IncomingMessage
                {
                    ChannelType = ChannelType.Messenger,
                    SenderExternalId = evt.Sender.Id,
                    SenderName = null,
                    ExternalMessageId = evt.Message.Mid,
                    MessageType = evt.Message.Text is null ? MessageType.Other : MessageType.Text,
                    Text = evt.Message.Text,
                    SentAt = DateTimeOffset.FromUnixTimeMilliseconds(evt.Timestamp).UtcDateTime
                });
            }
        }

        return result;
    }

    public async Task SendMessageAsync(string recipientExternalId, string text)
    {
        var token = await _settings.GetRequiredAsync(ChannelType.Messenger, "PageAccessToken");
        var pageId = await _settings.GetRequiredAsync(ChannelType.Messenger, "PageId");
        var version = await _settings.GetAsync(ChannelType.Messenger, "ApiVersion") ?? "v27.0";

        var url = $"https://graph.facebook.com/{version}/{pageId}/messages";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new
        {
            recipient = new { id = recipientExternalId },
            messaging_type = "RESPONSE",
            message = new { text = text }
        });

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Messenger {(int)response.StatusCode}: {error}");
        }
    }
}