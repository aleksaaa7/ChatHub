using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace ChatHub.Infrastructure.Channels.Viber;

public class ViberAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public ViberAdapter(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public ChannelType ChannelType => ChannelType.Viber;

    public IReadOnlyList<IncomingMessage> ParseWebhook(string payload)
    {
        var callback = JsonSerializer.Deserialize<ViberCallback>(payload);

        if (callback is null
            || callback.Event != "message"
            || callback.Sender is null
            || callback.Message is null)
        {
            return [];
        }

        var incoming = new IncomingMessage
        {
            ChannelType = ChannelType.Viber,
            SenderExternalId = callback.Sender.Id,
            SenderName = callback.Sender.Name,
            ExternalMessageId = callback.MessageToken.ToString(),
            MessageType = callback.Message.Type == "text" ? MessageType.Text : MessageType.Other,
            Text = callback.Message.Text,
            SentAt = DateTimeOffset.FromUnixTimeMilliseconds(callback.Timestamp).UtcDateTime
        };

        return [incoming];
    }

    public async Task SendMessageAsync(string recipientExternalId, string text)
    {
        var token = _configuration["Viber:AuthToken"];
        var botName = _configuration["Viber:BotName"] ?? "ChatHub";

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://chatapi.viber.com/pa/send_message");
        request.Headers.Add("X-Viber-Auth-Token", token);
        request.Content = JsonContent.Create(new
        {
            receiver = recipientExternalId,
            min_api_version = 1,
            sender = new { name = botName },
            type = "text",
            text = text
        });

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ViberSendResponse>();

        if (result is null || result.Status != 0)
        {
            throw new HttpRequestException($"Viber status {result?.Status}: {result?.StatusMessage}");
        }
    }
}