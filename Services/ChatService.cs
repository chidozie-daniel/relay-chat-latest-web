using System;
using System.Collections.Generic;
using RelayChat.Web.Data.Repositories;
using RelayChat.Web.Models;

namespace RelayChat.Web.Services
{
    /// <summary>
    /// Business-logic layer for chat operations (DMs and channels).
    /// Injected with repository interfaces — no direct EF dependency.
    /// </summary>
    public class ChatService
    {
        // ── Delegates for event notifications ───────────────────────────────
        
        /// <summary>Delegate for message-sent events.</summary>
        public delegate void MessageSentHandler(Message message, User sender);
        
        /// <summary>Delegate for channel-created events.</summary>
        public delegate void ChannelCreatedHandler(Channel channel, User creator);
        
        /// <summary>Delegate for user search operations.</summary>
        public delegate List<User> UserSearchDelegate(string query);

        // ── Events (multicast delegates) ────────────────────────────────────
        
        /// <summary>Fires when a direct message is sent.</summary>
        public event MessageSentHandler OnDirectMessageSent;
        
        /// <summary>Fires when a channel message is sent.</summary>
        public event MessageSentHandler OnChannelMessageSent;
        
        /// <summary>Fires when a new channel is created.</summary>
        public event ChannelCreatedHandler OnChannelCreated;

        private readonly IMessageRepository      _messages;
        private readonly IConversationRepository _conversations;
        private readonly IChannelRepository      _channels;
        private readonly IUserRepository         _users;

        public ChatService(
            IMessageRepository      messages,
            IConversationRepository conversations,
            IChannelRepository      channels,
            IUserRepository         users)
        {
            _messages      = messages      ?? throw new ArgumentNullException(nameof(messages));
            _conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _channels      = channels      ?? throw new ArgumentNullException(nameof(channels));
            _users         = users         ?? throw new ArgumentNullException(nameof(users));
        }

        // ── Direct messages ─────────────────────────────────────────────────

        public Conversation GetOrCreateConversation(int myId, int otherId)
            => _conversations.GetOrCreate(myId, otherId);

        public List<Conversation> GetMyConversations(int userId)
            => _conversations.GetByUser(userId);

        public List<Message> GetDirectMessages(int conversationId)
            => _messages.GetByConversation(conversationId);

        public void SendDirectMessage(int conversationId, int senderUserId, string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return;
            var message = new Message
            {
                ConversationId = conversationId,
                SenderUserId   = senderUserId,
                Body           = body.Trim(),
                SentAt         = DateTime.UtcNow
            };
            _messages.Add(message);

            // Fire the delegate if any handlers are subscribed
            User sender = _users.GetById(senderUserId);
            OnDirectMessageSent?.Invoke(message, sender);
        }

        // ── Channels ────────────────────────────────────────────────────────

        public List<Channel> GetMyChannels(int userId)
            => _channels.GetByMember(userId);

        public Channel GetChannel(int channelId)
            => _channels.GetById(channelId);

        public Channel CreateChannel(string name, string topic, string icon, int ownerUserId)
        {
            var ch = new Channel
            {
                Name        = name.Trim(),
                Topic       = topic?.Trim(),
                Icon        = string.IsNullOrWhiteSpace(icon) ? "💬" : icon,
                OwnerUserId = ownerUserId,
                CreatedAt   = DateTime.UtcNow
            };
            _channels.Add(ch);
            _channels.AddMember(ch.ChannelId, ownerUserId);

            // Fire the delegate if any handlers are subscribed
            User creator = _users.GetById(ownerUserId);
            OnChannelCreated?.Invoke(ch, creator);
            return ch;
        }

        public List<Message> GetChannelMessages(int channelId)
            => _messages.GetByChannel(channelId);

        public void SendChannelMessage(int channelId, int senderUserId, string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return;
            var message = new Message
            {
                ChannelId    = channelId,
                SenderUserId = senderUserId,
                Body         = body.Trim(),
                SentAt       = DateTime.UtcNow
            };
            _messages.Add(message);

            // Fire the delegate if any handlers are subscribed
            User sender = _users.GetById(senderUserId);
            OnChannelMessageSent?.Invoke(message, sender);
        }

        // ── User search ─────────────────────────────────────────────────────

        public List<User> SearchUsers(string query)
            => _users.Search(query);
    }
}
