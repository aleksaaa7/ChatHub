using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;

namespace ChatHub.Infrastructure.Channels.WhatsApp;

public class WhatsAppAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IChannelSettings _settings;

    public WhatsAppAdapter(HttpClient httpClient, IChannelSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
    }

    public ChannelType ChannelType => ChannelType.WhatsApp;

    public IReadOnlyList<IncomingMessage> ParseWebhook(string payload)
    {
        var webhook = JsonSerializer.Deserialize<WhatsAppWebhook>(payload);
        var result = new List<IncomingMessage>();

        if (webhook is null)
        {
            return result;
        }

        foreach (var entry in webhook.Entry)
        {
            foreach (var change in entry.Changes)
            {
                var value = change.Value;
                if (value is null)
                {
                    continue;
                }

                foreach (var message in value.Messages)
                {
                    var contact = value.Contacts.FirstOrDefault(c => c.WaId == message.From);

                    result.Add(new IncomingMessage
                    {
                        ChannelType = ChannelType.WhatsApp,
                        SenderExternalId = message.From,
                        SenderName = contact?.Profile?.Name,
                        ExternalMessageId = message.Id,
                        MessageType = message.Type == "text" ? MessageType.Text : MessageType.Other,
                        Text = message.Text?.Body,
                        SentAt = DateTimeOffset.FromUnixTimeSeconds(long.Parse(message.Timestamp)).UtcDateTime
                    });
                }
            }
        }

        return result;
    }

    public async Task SendMessageAsync(string recipientExternalId, string text)
    {
        var token = await _settings.GetRequiredAsync(ChannelType.WhatsApp, "AccessToken");
        var phoneNumberId = await _settings.GetRequiredAsync(ChannelType.WhatsApp, "PhoneNumberId");
        var version = await _settings.GetAsync(ChannelType.WhatsApp, "ApiVersion") ?? "v27.0";

        var url = $"https://graph.facebook.com/{version}/{phoneNumberId}/messages";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new
        {
            messaging_product = "whatsapp",
            to = recipientExternalId,
            type = "text",
            text = new { body = text }
        });

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"WhatsApp {(int)response.StatusCode}: {error}");
        }
    }
}