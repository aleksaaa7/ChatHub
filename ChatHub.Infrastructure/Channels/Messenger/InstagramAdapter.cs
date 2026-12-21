using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using ChatHub.Infrastructure.Channels.Messenger;
using Microsoft.Extensions.Configuration;

namespace ChatHub.Infrastructure.Channels.Instagram;

public class InstagramAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public InstagramAdapter(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public ChannelType ChannelType => ChannelType.Instagram;

   
    public IReadOnlyList<IncomingMessage> ParseWebhook(string payload)
    {
        var webhook = JsonSerializer.Deserialize<MessengerWebhook>(payload);
        var result = new List<IncomingMessage>();

        if (webhook is null || webhook.Object != "instagram")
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
                    ChannelType = ChannelType.Instagram,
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
        var token = _configuration["Instagram:AccessToken"];
        var accountId = _configuration["Instagram:AccountId"];
        var version = _configuration["Instagram:ApiVersion"];

        var url = $"https://graph.facebook.com/{version}/{accountId}/messages";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(new
        {
            recipient = new { id = recipientExternalId },
            message = new { text = text }
        });

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Instagram {(int)response.StatusCode}: {error}");
        }
    }
}