using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace ChatHub.Infrastructure.Channels.Messenger;

public class MessengerAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public MessengerAdapter(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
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
        var token = _configuration["Messenger:PageAccessToken"];
        var pageId = _configuration["Messenger:PageId"];
        var version = _configuration["Messenger:ApiVersion"];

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
        response.EnsureSuccessStatusCode();
    }
}