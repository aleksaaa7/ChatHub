using System.Text.Json.Serialization;

namespace ChatHub.Infrastructure.Channels.Viber;

public class ViberCallback
{
    [JsonPropertyName("event")]
    public string Event { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }

    [JsonPropertyName("message_token")]
    public long MessageToken { get; set; }

    [JsonPropertyName("sender")]
    public ViberUser? Sender { get; set; }

    [JsonPropertyName("message")]
    public ViberMessage? Message { get; set; }
}

public class ViberUser
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class ViberMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

public class ViberSendResponse
{
    [JsonPropertyName("status")]
    public int Status { get; set; }

    [JsonPropertyName("status_message")]
    public string? StatusMessage { get; set; }
}