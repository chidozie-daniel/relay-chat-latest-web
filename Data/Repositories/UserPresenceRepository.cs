using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Data.SqlClient;
using System.Text;
using System.Threading;
using RelayChat.Web.Models;

namespace RelayChat.Web.Data.Repositories
{
    public class UserPresenceRepository : IUserPresenceRepository
    {
        public UserPresence GetByUserId(int userId)
        {
            using (var db = new RelayChatDbContext())
                return db.UserPresences
                    .Where(up => up.UserId == userId)
                    .OrderByDescending(up => up.LastHeartbeat)
                    .FirstOrDefault();
        }

        public void Add(UserPresence presence)
        {
            using (var db = new RelayChatDbContext())
            {
                db.UserPresences.Add(presence);
                db.SaveChanges();
            }
        }

        public void Update(UserPresence presence)
        {
            using (var db = new RelayChatDbContext())
            {
                db.Entry(presence).State = System.Data.Entity.EntityState.Modified;
                db.SaveChanges();
            }
        }

        public void Remove(int userId)
        {
            using (var db = new RelayChatDbContext())
            {
                var presences = db.UserPresences.Where(up => up.UserId == userId).ToList();
                if (presences.Count > 0)
                {
                    db.UserPresences.RemoveRange(presences);
                    db.SaveChanges();
                }
            }
        }

        public List<UserPresence> GetOnlineUsers()
        {
            DateTime cutoff = DateTime.UtcNow.AddMinutes(-65);
            using (var db = new RelayChatDbContext())
                return db.UserPresences
                    .Include(up => up.User)
                    .Where(up => up.Status == "Online" &&
                                 up.SessionKey != null &&
                                 up.LastHeartbeat >= cutoff)
                    .ToList();
        }

        public void SetSessionStatus(int userId, string sessionId, string ipAddress, bool online)
        {
            if (userId <= 0) throw new ArgumentOutOfRangeException(nameof(userId));
            if (string.IsNullOrWhiteSpace(sessionId)) throw new ArgumentException("Session ID is required.", nameof(sessionId));

            var sessionKey = HashSessionId(sessionId);
            var now = DateTime.UtcNow;
            RetryDeadlocks(() => SaveSessionStatus(userId, sessionKey, ipAddress, online, now));
        }

        private static void SaveSessionStatus(int userId, string sessionKey, string ipAddress, bool online, DateTime now)
        {
            using (var db = new RelayChatDbContext())
            {
                var presence = db.UserPresences.FirstOrDefault(p =>
                    p.UserId == userId && p.SessionKey == sessionKey);

                if (presence == null && online)
                {
                    presence = new UserPresence
                    {
                        UserId = userId,
                        SessionKey = sessionKey
                    };
                    db.UserPresences.Add(presence);
                }

                if (presence != null)
                {
                    presence.Status = online ? "Online" : "Offline";
                    presence.LastHeartbeat = now;
                    presence.UpdatedAt = now;
                    if (!string.IsNullOrWhiteSpace(ipAddress))
                        presence.IpAddress = ipAddress;
                }

                db.SaveChanges();
            }

            UpdateUserOnlineStatus(userId, online, now);
        }

        public void RefreshExpiredSessions()
        {
            RetryDeadlocks(RefreshExpiredSessionsCore);
        }

        private static void RefreshExpiredSessionsCore()
        {
            var now = DateTime.UtcNow;
            DateTime cutoff = now.AddMinutes(-65);
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE dbo.UserPresences
                      SET Status = N'Offline', UpdatedAt = @now
                      WHERE Status = N'Online'
                        AND (SessionKey IS NULL OR LastHeartbeat < @cutoff)",
                    new SqlParameter("@now", now),
                    new SqlParameter("@cutoff", cutoff));

            DateTime activeCutoff = now.AddMinutes(-65);
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE u
                      SET u.IsOnline = CASE WHEN EXISTS (
                          SELECT 1 FROM dbo.UserPresences p
                          WHERE p.UserId = u.UserId
                            AND p.Status = N'Online'
                            AND p.SessionKey IS NOT NULL
                            AND p.LastHeartbeat >= @cutoff
                      ) THEN 1 ELSE 0 END
                      FROM dbo.Users u
                      WHERE u.IsOnline = 1 OR EXISTS (
                          SELECT 1 FROM dbo.UserPresences p
                          WHERE p.UserId = u.UserId
                            AND p.Status = N'Online'
                            AND p.SessionKey IS NOT NULL
                            AND p.LastHeartbeat >= @cutoff
                      )",
                    new SqlParameter("@cutoff", activeCutoff));
        }

        private static void UpdateUserOnlineStatus(int userId, bool sessionOnline, DateTime now)
        {
            DateTime cutoff = now.AddMinutes(-65);
            using (var db = new RelayChatDbContext())
                db.Database.ExecuteSqlCommand(
                    @"UPDATE u
                      SET u.IsOnline = CASE WHEN EXISTS (
                          SELECT 1 FROM dbo.UserPresences p
                          WHERE p.UserId = u.UserId
                            AND p.Status = N'Online'
                            AND p.SessionKey IS NOT NULL
                            AND p.LastHeartbeat >= @cutoff
                      ) THEN 1 ELSE 0 END,
                      u.LastSeenAt = CASE
                          WHEN @sessionOnline = 1 OR NOT EXISTS (
                              SELECT 1 FROM dbo.UserPresences p
                              WHERE p.UserId = u.UserId
                                AND p.Status = N'Online'
                                AND p.SessionKey IS NOT NULL
                                AND p.LastHeartbeat >= @cutoff
                          ) THEN @now ELSE u.LastSeenAt END
                      FROM dbo.Users u
                      WHERE u.UserId = @userId",
                    new SqlParameter("@cutoff", cutoff),
                    new SqlParameter("@sessionOnline", sessionOnline),
                    new SqlParameter("@now", now),
                    new SqlParameter("@userId", userId));
        }

        private static void RetryDeadlocks(Action operation)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    operation();
                    return;
                }
                catch (Exception ex)
                {
                    if (!IsDeadlock(ex) || attempt >= 2)
                        throw;

                    Thread.Sleep(50 * (attempt + 1));
                }
            }
        }

        private static bool IsDeadlock(Exception error)
        {
            while (error != null)
            {
                var sqlException = error as SqlException;
                if (sqlException != null && sqlException.Number == 1205)
                    return true;

                error = error.InnerException;
            }

            return false;
        }

        private static string HashSessionId(string sessionId)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(sessionId));
                return BitConverter.ToString(hash).Replace("-", string.Empty);
            }
        }
    }
}