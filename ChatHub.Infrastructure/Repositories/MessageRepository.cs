using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Entities;
using ChatHub.Domain.Enums;
using ChatHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace ChatHub.Infrastructure.Repositories
{
    public class MessageRepository : IMessageRepository
    {
        private readonly HubDbContext _context;
        public MessageRepository(HubDbContext context)
        {
            _context = context;
        }
        public async Task AddContactAsync(Contact contact)
        {
           await _context.Contacts.AddAsync(contact);
        }

        public async Task AddConversationAsync(Conversation conversation)
        {
            await _context.Conversations.AddAsync(conversation);
        }

        public async Task AddMessageAsync(Message message)
        {
            await _context.Messages.AddAsync(message);
        }

        public async Task<Contact?> FindContactAsync(ChannelType channelType, string externalId)
        {
            return await _context.Contacts.FirstOrDefaultAsync(c => c.ChannelType == channelType && c.ExternalId == externalId);
        }

        public async Task<Conversation?> FindConversationAsync(int contactId)
        {
            return await _context.Conversations
                .FirstOrDefaultAsync(c => c.ContactId == contactId);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
        public async Task<bool> MessageExistsAsync(int conversationId, string externalId)
        {
            return await _context.Messages
                .AnyAsync(m => m.ConversationId == conversationId && m.ExternalId == externalId);
        }
        public async Task<Conversation?> GetConversationWithContactAsync(int conversationId)
        {
            return await _context.Conversations
                .Include(c => c.Contact)
                .FirstOrDefaultAsync(c => c.Id == conversationId);
        }
        public async Task<List<ConversationSummaryDto>> GetConversationsAsync()
        {
            return await _context.Conversations
                .OrderByDescending(c => c.LastMessageAt)
                .Select(c => new ConversationSummaryDto
                {
                    Id = c.Id,
                    ContactName = c.Contact.Name,
                    ChannelType = c.Contact.ChannelType,
                    LastMessageText = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .Select(m => m.Text)
                        .FirstOrDefault(),
                    LastMessageAt = c.LastMessageAt
                })
                .ToListAsync();
        }

        public async Task<List<MessageDto>> GetMessagesAsync(int conversationId)
        {
            return await _context.Messages
                .Where(m => m.ConversationId == conversationId)
                .OrderBy(m => m.SentAt)
                .Select(m => new MessageDto
                {
                    Id = m.Id,
                    ConversationId = m.ConversationId,
                    ContactName = m.Conversation.Contact.Name,
                    ChannelType = m.Conversation.Contact.ChannelType,
                    Direction = m.Direction,
                    Text = m.Text,
                    SentAt = m.SentAt
                })
                .ToListAsync();
        }
    }
}
