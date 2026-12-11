using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using RelayChat.Web.Models;

namespace RelayChat.Web.Data.Repositories
{
    public class ConversationRepository : IConversationRepository
    {
        public Conversation GetById(int conversationId)
        {
            using (var db = new RelayChatDbContext())
                return db.Conversations
                    .Include(c => c.UserA)
                    .Include(c => c.UserB)
                    .FirstOrDefault(c => c.ConversationId == conversationId);
        }

        public Conversation GetByUsers(int userAId, int userBId)
        {
            using (var db = new RelayChatDbContext())
                return db.Conversations
                    .Include(c => c.UserA)
                    .Include(c => c.UserB)
                    .FirstOrDefault(c =>
                        (c.UserAId == userAId && c.UserBId == userBId) ||
                        (c.UserAId == userBId && c.UserBId == userAId));
        }

        public List<Conversation> GetByUser(int userId)
        {
            using (var db = new RelayChatDbContext())
                return db.Conversations
                    .Include(c => c.UserA)
                    .Include(c => c.UserB)
                    .Where(c => (c.UserAId == userId || c.UserBId == userId) &&
                                !db.HiddenConversations.Any(hc =>
                                    hc.ConversationId == c.ConversationId && hc.UserId == userId))
                    .ToList();
        }

        public Conversation GetOrCreate(int userAId, int userBId)
        {
            var existing = GetByUsers(userAId, userBId);
            if (existing != null)
            {
                RestoreForUser(existing.ConversationId, userAId);
                return existing;
            }

            int newId;
            using (var db = new RelayChatDbContext())
            {
                var convo = new Conversation
                {
                    UserAId   = userAId,
                    UserBId   = userBId,
                    CreatedAt = DateTime.UtcNow
                };
                db.Conversations.Add(convo);
                db.SaveChanges();
                newId = convo.ConversationId;
            }

            // Reload with navigation properties so callers get UserA/UserB populated.
            return GetById(newId);
        }

        public bool HideForUser(int conversationId, int userId)
        {
            using (var db = new RelayChatDbContext())
            {
                bool isParticipant = db.Conversations.Any(c =>
                    c.ConversationId == conversationId &&
                    (c.UserAId == userId || c.UserBId == userId));
                if (!isParticipant) return false;

                bool alreadyHidden = db.HiddenConversations.Any(hc =>
                    hc.ConversationId == conversationId && hc.UserId == userId);
                if (!alreadyHidden)
                {
                    db.HiddenConversations.Add(new HiddenConversation
                    {
                        ConversationId = conversationId,
                        UserId = userId,
                        HiddenAt = DateTime.UtcNow
                    });
                    db.SaveChanges();
                }

                return true;
            }
        }

        public void RestoreForUser(int conversationId, int userId)
        {
            using (var db = new RelayChatDbContext())
            {
                var hidden = db.HiddenConversations.FirstOrDefault(hc =>
                    hc.ConversationId == conversationId && hc.UserId == userId);
                if (hidden == null) return;

                db.HiddenConversations.Remove(hidden);
                db.SaveChanges();
            }
        }
    }
}
