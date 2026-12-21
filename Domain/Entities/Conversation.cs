using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Domain.Entities
{
    public class Conversation
    {
        public int Id { get; set; }
        public int ContactId { get; set; }
        public Contact Contact { get; set; } = null!;
        public DateTime LastMessageAt { get; set; }

        public List<Message> Messages { get; set; } = new();
    }
}
