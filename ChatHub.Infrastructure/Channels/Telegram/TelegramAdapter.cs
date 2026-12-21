using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace ChatHub.Infrastructure.Channels.Telegram;

public class TelegramAdapter : IChannelAdapter
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public TelegramAdapter(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public ChannelType ChannelType => ChannelType.Telegram;

   
    public IReadOnlyList<IncomingMessage> ParseWebhook(string payload)
    {
        var update = JsonSerializer.Deserialize<TelegramUpdate>(payload); // pretvara json u nas format

        if (update?.Message is null)
        {
            return [];
        }

        var message = update.Message;

        var senderName = message.From is null
            ? null
            : $"{message.From.FirstName} {message.From.LastName}".Trim();

        var incoming = new IncomingMessage
        {
            ChannelType = ChannelType.Telegram,
            SenderExternalId = message.Chat.Id.ToString(),
            SenderName = senderName,
            ExternalMessageId = message.MessageId.ToString(),
            MessageType = message.Text is null ? MessageType.Other : MessageType.Text,
            Text = message.Text,
            SentAt = DateTimeOffset.FromUnixTimeSeconds(message.Date).UtcDateTime
        };

        return [incoming];
    }

    public async Task SendMessageAsync(string recipientExternalId, string text)
    {
        var token = _configuration["Telegram:BotToken"];
        var url = $"https://api.telegram.org/bot{token}/sendMessage";

        var response = await _httpClient.PostAsJsonAsync(url, new
        {
            chat_id = recipientExternalId,
            text = text
        });

        response.EnsureSuccessStatusCode();
    }
}