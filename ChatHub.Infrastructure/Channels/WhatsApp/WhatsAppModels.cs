using System.Text.Json.Serialization;

namespace ChatHub.Infrastructure.Channels.WhatsApp;

public class WhatsAppWebhook
{
    [JsonPropertyName("entry")]
    public List<WhatsAppEntry> Entry { get; set; } = new();
}

public class WhatsAppEntry
{
    [JsonPropertyName("changes")]
    public List<WhatsAppChange> Changes { get; set; } = new();
}

public class WhatsAppChange
{
    [JsonPropertyName("value")]
    public WhatsAppValue? Value { get; set; }
}

public class WhatsAppValue
{
    [JsonPropertyName("contacts")]
    public List<WhatsAppContact> Contacts { get; set; } = new();

    [JsonPropertyName("messages")]
    public List<WhatsAppMessage> Messages { get; set; } = new();
}

public class WhatsAppContact
{
    [JsonPropertyName("wa_id")]
    public string WaId { get; set; } = string.Empty;

    [JsonPropertyName("profile")]
    public WhatsAppProfile? Profile { get; set; }
}

public class WhatsAppProfile
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class WhatsAppMessage
{
    [JsonPropertyName("from")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public WhatsAppText? Text { get; set; }
}

public class WhatsAppText
{
    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;
}