namespace ChatHub.Application.Interfaces;

public interface IWebhookRegistrar
{
    Task RegisterWebhookAsync(string webhookUrl, IReadOnlyDictionary<string, string> settings);
}