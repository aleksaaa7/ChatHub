using System.Net.Http.Json;
using System.Text.Json;
using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Enums;

namespace ChatHub.Infrastructure.Channels.Telegram;

public class TelegramAdapter : IChannelAdapter, IWebhookRegistrar
{
    private readonly HttpClient _httpClient;
    private readonly IChannelSettings _settings;

    public TelegramAdapter(HttpClient httpClient, IChannelSettings settings)
    {
        _httpClient = httpClient;
        _settings = settings;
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
        var token = await _settings.GetRequiredAsync(ChannelType.Telegram, "BotToken");
        var url = $"https://api.telegram.org/bot{token}/sendMessage";

        var response = await _httpClient.PostAsJsonAsync(url, new
        {
            chat_id = recipientExternalId,
            text = text
        });

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Telegram {(int)response.StatusCode}: {error}");
        }
    }
    public async Task RegisterWebhookAsync(string webhookUrl, IReadOnlyDictionary<string, string> settings)
    {
        var token = settings["BotToken"];
        settings.TryGetValue("WebhookSecret", out var secret);

        var response = await _httpClient.PostAsJsonAsync(
            $"https://api.telegram.org/bot{token}/setWebhook",
            new { url = webhookUrl, secret_token = secret });

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Telegram setWebhook {(int)response.StatusCode}: {error}");
        }
    }
}