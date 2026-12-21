using ChatHub.Application.Models;
using ChatHub.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Application.Interfaces
{
    public interface IChannelAdapter
    {
        ChannelType ChannelType { get; }
        Task SendMessageAsync(string recipientExternalId, string text);
        IReadOnlyList<IncomingMessage> ParseWebhook(string payload); // samo da se procita nema eddita
    }
}
