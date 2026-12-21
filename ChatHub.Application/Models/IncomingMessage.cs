using ChatHub.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Application.Models
{
    public class IncomingMessage
    {
        public ChannelType ChannelType { get; set; }
        public string? SenderName { get; set; }

        public string SenderExternalId { get; set; } = string.Empty;
        public string? ExternalMessageId { get; set; }
        public string? MediaFileId  { get; set; }
        public MessageType MessageType { get; set; }
        public string? Text { get; set; }
        public DateTime SentAt { get; set; }



    }
}
