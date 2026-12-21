using ChatHub.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Domain.Entities
{
    public class Contact
    {
        public int Id { get; set; }
        public string ExternalId { get; set; } = string.Empty;
        public ChannelType ChannelType { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
