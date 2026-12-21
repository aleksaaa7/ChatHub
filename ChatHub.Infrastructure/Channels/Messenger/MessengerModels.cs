using System.Text.Json.Serialization;

namespace ChatHub.Infrastructure.Channels.Messenger;

public class MessengerWebhook
{
    [JsonPropertyName("object")]
    public string Object { get; set; } = string.Empty;

    [JsonPropertyName("entry")]
    public List<MessengerEntry> Entry { get; set; } = new();
}

public class MessengerEntry
{
    [JsonPropertyName("messaging")]
    public List<MessengerEvent> Messaging { get; set; } = new();
}

public class MessengerEvent
{
    [JsonPropertyName("sender")]
    public MessengerParticipant? Sender { get; set; }

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }

    [JsonPropertyName("message")]
    public MessengerMessage? Message { get; set; }
}

public class MessengerParticipant
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

public class MessengerMessage
{
    [JsonPropertyName("mid")]
    public string Mid { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("is_echo")]
    public bool IsEcho { get; set; }
}