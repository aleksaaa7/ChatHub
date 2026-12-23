using ChatHub.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Domain.Entities
{
    public class Message
    {
        public int Id { get; set; }
        public Conversation Conversation { get; set; } = null!;
        public int ConversationId { get; set; } 
        public MessageDirection Direction { get; set; }
        public string? ExternalId { get; set; }
        public MessageType Type { get; set; }
        public string? Text { get; set; }
        public string? MediaPath { get; set; } // u buducnosti za media
        public DateTime SentAt { get; set; }

    }
}
