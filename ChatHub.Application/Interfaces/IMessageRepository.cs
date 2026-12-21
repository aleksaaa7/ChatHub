using ChatHub.Application.Models;
using ChatHub.Domain.Entities;
using ChatHub.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Application.Interfaces
{
    public interface IMessageRepository
    {
        Task AddContactAsync(Contact contact);
        Task<Contact?> FindContactAsync(ChannelType channelType, string externalId);
        Task AddConversationAsync(Conversation conversation);
        Task AddMessageAsync(Message message);
        Task<Conversation?> FindConversationAsync(int contactId);
        Task<bool> MessageExistsAsync(int conversationId, string externalId);
        Task<Conversation?> GetConversationWithContactAsync(int conversationId);
        Task<List<ConversationSummaryDto>> GetConversationsAsync();
        Task<List<MessageDto>> GetMessagesAsync(int conversationId);

        Task SaveChangesAsync();
    }
}
