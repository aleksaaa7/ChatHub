using ChatHub.Application.Interfaces;
using ChatHub.Application.Models;
using ChatHub.Domain.Entities;
using ChatHub.Domain.Enums;

namespace ChatHub.Application.Services
{
    public class MessageService
    {
        private readonly IMessageRepository _repository;
        private readonly IEnumerable<IChannelAdapter> _adapters;

        public MessageService(IMessageRepository repository, IEnumerable<IChannelAdapter> adapters)
        {
            _repository = repository;
            _adapters = adapters;
        }

        public async Task ProcessIncomingAsync(IncomingMessage incomingMessage)
        {
            var contact = await _repository.FindContactAsync(incomingMessage.ChannelType, incomingMessage.SenderExternalId);
            Conversation? conversation = null;

            if (contact == null)
            {
                contact = new Contact
                {
                    ChannelType = incomingMessage.ChannelType,
                    ExternalId = incomingMessage.SenderExternalId,
                    Name = incomingMessage.SenderName ?? incomingMessage.SenderExternalId // ako ima ime ovog sto salje uzece ga, ako ne uzima senderexid
                };
                await _repository.AddContactAsync(contact);
            }
            else
            {
                conversation = await _repository.FindConversationAsync(contact.Id);
            }

            if (conversation == null)
            {
                conversation = new Conversation
                {
                    Contact = contact
                };
                await _repository.AddConversationAsync(conversation);
            }

            if (conversation.Id > 0 && incomingMessage.ExternalMessageId is not null) // ako vec postoji sa tim id znaci ne isti tekst nego id por
            {
                var alreadyExists = await _repository.MessageExistsAsync(conversation.Id, incomingMessage.ExternalMessageId);

                if (alreadyExists)
                {
                    return;
                }
            }

            var message = new Message // pravi poruku ako sve proodje
            {
                Conversation = conversation,
                Direction = MessageDirection.Incoming,
                ExternalId = incomingMessage.ExternalMessageId,
                Type = incomingMessage.MessageType,
                Text = incomingMessage.Text,
                SentAt = incomingMessage.SentAt
            };

            conversation.LastMessageAt = incomingMessage.SentAt;

            await _repository.AddMessageAsync(message);
            await _repository.SaveChangesAsync();
        }

        public async Task SendReplyAsync(int conversationId, string text)
        {
            
            var conversation = await _repository.GetConversationWithContactAsync(conversationId);

            if (conversation is null)
            {
                throw new InvalidOperationException($"Razgovor {conversationId} ne postoji.");
            }

            var adapter = _adapters.First(a => a.ChannelType == conversation.Contact.ChannelType); // bira adapter po kanalu
    
            await adapter.SendMessageAsync(conversation.Contact.ExternalId, text);

            var message = new Message
            {
                Conversation = conversation,
                Direction = MessageDirection.Outgoing,
                Type = MessageType.Text,
                Text = text,
                SentAt = DateTime.UtcNow
            };

            conversation.LastMessageAt = message.SentAt;

            await _repository.AddMessageAsync(message);
            await _repository.SaveChangesAsync();
        }
    }
}