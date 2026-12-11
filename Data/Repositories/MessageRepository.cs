using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using RelayChat.Web.Models;

namespace RelayChat.Web.Data.Repositories
{
    public class MessageRepository : IMessageRepository
    {
        public Message GetById(int messageId)
        {
            using (var db = new RelayChatDbContext())
                return db.Messages
                    .Include(m => m.Sender)
                    .FirstOrDefault(m => m.MessageId == messageId);
        }

        public List<Message> GetByConversation(int conversationId)
        {
            using (var db = new RelayChatDbContext())
                return db.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.ConversationId == conversationId && m.ParentMessageId == null)
                    .OrderBy(m => m.SentAt)
                    .ToList();
        }

        public List<Message> GetByChannel(int channelId)
        {
            using (var db = new RelayChatDbContext())
                return db.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.ChannelId == channelId && m.ParentMessageId == null)
                    .OrderBy(m => m.SentAt)
                    .ToList();
        }

        public void MarkConversationRead(int conversationId, int userId)
        {
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE dbo.Messages
                      SET IsRead = 1
                      WHERE ConversationId = @conversationId
                        AND SenderUserId <> @userId
                        AND IsRead = 0",
                    new SqlParameter("@conversationId", conversationId),
                    new SqlParameter("@userId", userId));
        }

        public void MarkChannelRead(int channelId, int userId)
        {
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE dbo.Messages
                      SET IsRead = 1
                      WHERE ChannelId = @channelId
                        AND SenderUserId <> @userId
                        AND IsRead = 0",
                    new SqlParameter("@channelId", channelId),
                    new SqlParameter("@userId", userId));
        }

        public void MarkAllRead(int userId)
        {
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE m
                      SET IsRead = 1
                      FROM dbo.Messages AS m
                      WHERE m.IsRead = 0
                        AND m.SenderUserId <> @userId
                        AND (
                            (m.ConversationId IS NOT NULL AND EXISTS (
                                SELECT 1
                                FROM dbo.Conversations AS c
                                WHERE c.ConversationId = m.ConversationId
                                  AND (c.UserAId = @userId OR c.UserBId = @userId)
                            ))
                            OR
                            (m.ChannelId IS NOT NULL AND EXISTS (
                                SELECT 1
                                FROM dbo.ChannelMembers AS cm
                                WHERE cm.ChannelId = m.ChannelId
                                  AND cm.UserId = @userId
                            ))
                        )",
                    new SqlParameter("@userId", userId));
        }

        public List<Message> GetReplies(int parentMessageId)
        {
            using (var db = new RelayChatDbContext())
                return db.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.ParentMessageId == parentMessageId)
                    .OrderBy(m => m.SentAt)
                    .ToList();
        }

        public void Add(Message message)
        {
            using (var db = new RelayChatDbContext())
            using (var transaction = db.Database.BeginTransaction())
            {
                db.Messages.Add(message);
                db.SaveChanges();

                if (message.ConversationId.HasValue)
                {
                    var hidden = db.HiddenConversations
                        .Where(hc => hc.ConversationId == message.ConversationId.Value)
                        .ToList();
                    if (hidden.Count > 0)
                    {
                        db.HiddenConversations.RemoveRange(hidden);
                        db.SaveChanges();
                    }
                }

                transaction.Commit();
            }
        }

        public void Update(Message message)
        {
            using (var db = new RelayChatDbContext())
            {
                db.Entry(message).State = EntityState.Modified;
                db.SaveChanges();
            }
        }

        public void MarkDeleted(int messageId)
        {
            using (var db = new RelayChatDbContext())
            {
                var msg = db.Messages.Find(messageId);
                if (msg != null) { msg.IsDeleted = true; db.SaveChanges(); }
            }
        }

        public List<Message> GetFlagged()
        {
            using (var db = new RelayChatDbContext())
                return db.Messages
                    .Include(m => m.Sender)
                    .Where(m => m.IsFlagged && !m.IsDeleted)
                    .OrderByDescending(m => m.FlaggedAt ?? m.SentAt)
                    .ToList();
        }

        public void ClearFlag(int messageId)
        {
            using (var db = new RelayChatDbContext())
            {
                var msg = db.Messages.Find(messageId);
                if (msg != null)
                {
                    msg.IsFlagged  = false;
                    msg.FlaggedAt  = null;
                    db.SaveChanges();
                }
            }
        }

        public void Flag(int messageId)
        {
            using (var db = new RelayChatDbContext())
            {
                var msg = db.Messages.Find(messageId);
                if (msg != null && !msg.IsFlagged)
                {
                    msg.IsFlagged = true;
                    msg.FlaggedAt = System.DateTime.UtcNow;
                    db.SaveChanges();
                }
            }
        }

        public void Edit(int messageId, string newBody)
        {
            using (var db = new RelayChatDbContext())
            {
                var msg = db.Messages.Find(messageId);
                if (msg == null || msg.IsDeleted) return;

                // Record history
                db.MessageEdits.Add(new MessageEdit
                {
                    MessageId    = messageId,
                    PreviousBody = msg.Body,
                    EditedAt     = System.DateTime.UtcNow
                });

                msg.Body     = newBody.Trim();
                msg.IsEdited = true;
                db.SaveChanges();
            }
        }
    }
}
