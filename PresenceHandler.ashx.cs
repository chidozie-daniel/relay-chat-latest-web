using System;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using RelayChat.Web.Data;
using RelayChat.Web.Data.Repositories;

namespace RelayChat.Web
{
    /// <summary>
    /// Lightweight JSON endpoint for two operations, both called by the client
    /// on a timer without triggering a full UpdatePanel postback:
    ///
    ///   POST  action=heartbeat  — sets IsOnline=true, updates LastSeenAt,
    ///                             upserts UserPresence.LastHeartbeat.
    ///   POST  action=offline    — sets IsOnline=false.
    ///   POST  action=typing     — stores a typing signal in Session
    ///                             (convoType + convoId so other users can poll).
    ///   GET   action=poll       — returns unread message counts and any active
    ///                             typing signals for the current open conversation.
    ///
    /// Callers must be authenticated. All responses are JSON.
    /// </summary>
    public class PresenceHandler : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext ctx)
        {
            ctx.Response.ContentType = "application/json";
            ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);

            // ── Auth guard ───────────────────────────────────────────────
            var authCookie = ctx.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (authCookie == null) { ctx.Response.StatusCode = 401; ctx.Response.Write("{\"ok\":false}"); return; }

            FormsAuthenticationTicket ticket;
            try { ticket = FormsAuthentication.Decrypt(authCookie.Value); }
            catch { ctx.Response.StatusCode = 401; ctx.Response.Write("{\"ok\":false}"); return; }

            if (ticket == null || ticket.Expired)
            {
                ctx.Response.StatusCode = 401;
                ctx.Response.Write("{\"ok\":false,\"expired\":true}");
                return;
            }

            var userRepo = new UserRepository();
            var user = userRepo.GetByUsernameOrEmail(ticket.Name);
            if (user == null || user.IsSuspended)
            {
                ctx.Response.StatusCode = 403;
                ctx.Response.Write("{\"ok\":false}");
                return;
            }

            string action = (ctx.Request.Form["action"] ?? ctx.Request.QueryString["action"] ?? "").ToLower();

            switch (action)
            {
                case "heartbeat":
                    HandleHeartbeat(ctx, user, userRepo, online: true);
                    break;

                case "offline":
                    HandleHeartbeat(ctx, user, userRepo, online: false);
                    break;

                case "typing":
                    HandleTyping(ctx, user);
                    break;

                case "poll":
                    HandlePoll(ctx, user);
                    break;

                default:
                    ctx.Response.StatusCode = 400;
                    ctx.Response.Write("{\"ok\":false,\"error\":\"Unknown action.\"}");
                    break;
            }
        }

        // ── Heartbeat ────────────────────────────────────────────────────

        private static void HandleHeartbeat(HttpContext ctx, Models.User user,
            IUserRepository userRepo, bool online)
        {
            user.IsOnline  = online;
            user.LastSeenAt = DateTime.UtcNow;
            userRepo.Update(user);

            // Upsert UserPresence row
            using (var db = new RelayChatDbContext())
            {
                var presence = db.UserPresences.FirstOrDefault(p => p.UserId == user.UserId);
                if (presence == null)
                {
                    presence = new Models.UserPresence { UserId = user.UserId };
                    db.UserPresences.Add(presence);
                }
                presence.Status        = online ? "Online" : "Offline";
                presence.LastHeartbeat = DateTime.UtcNow;
                presence.UpdatedAt     = DateTime.UtcNow;
                presence.IpAddress     = ctx.Request.UserHostAddress;
                db.SaveChanges();
            }

            ctx.Response.Write("{\"ok\":true}");
        }

        // ── Typing signal ─────────────────────────────────────────────────
        // We store typing signals in a simple in-process dictionary.
        // For a multi-server deployment this would need a distributed cache;
        // for a single-server ASP.NET Web Forms app, static state is fine.

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, TypingEntry>
            TypingMap = new System.Collections.Concurrent.ConcurrentDictionary<string, TypingEntry>(StringComparer.OrdinalIgnoreCase);

        private sealed class TypingEntry
        {
            public string DisplayName { get; set; }
            public DateTime ExpiresAt { get; set; }
        }

        private static void HandleTyping(HttpContext ctx, Models.User user)
        {
            string convoType = ctx.Request.Form["convoType"] ?? "";
            string convoId   = ctx.Request.Form["convoId"]   ?? "";
            bool   isTyping  = (ctx.Request.Form["typing"] ?? "false") == "true";

            if (string.IsNullOrEmpty(convoType) || string.IsNullOrEmpty(convoId))
            {
                ctx.Response.Write("{\"ok\":false}");
                return;
            }

            string key = $"{convoType}_{convoId}_{user.UserId}";

            if (isTyping)
                TypingMap[key] = new TypingEntry
                {
                    DisplayName = user.DisplayName,
                    ExpiresAt   = DateTime.UtcNow.AddSeconds(4)
                };
            else
                TypingMap.TryRemove(key, out _);

            ctx.Response.Write("{\"ok\":true}");
        }

        // ── Poll ──────────────────────────────────────────────────────────

        private static void HandlePoll(HttpContext ctx, Models.User user)
        {
            string convoType = ctx.Request.QueryString["convoType"] ?? "";
            string convoId   = ctx.Request.QueryString["convoId"]   ?? "";

            // Collect active typing signals for the current conversation,
            // excluding the current user, and expire stale ones.
            var typingNames = new System.Collections.Generic.List<string>();
            var now = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(convoType) && !string.IsNullOrEmpty(convoId))
            {
                string prefix = $"{convoType}_{convoId}_";
                foreach (var kv in TypingMap)
                {
                    if (!kv.Key.StartsWith(prefix)) continue;
                    if (kv.Value.ExpiresAt < now) { TypingMap.TryRemove(kv.Key, out _); continue; }

                    // Key format: convoType_convoId_userId
                    var parts = kv.Key.Split('_');
                    if (parts.Length >= 3 && parts[2] != user.UserId.ToString())
                        typingNames.Add(kv.Value.DisplayName);
                }
            }

            // Total unread across all conversations and channels
            int totalUnread = 0;
            using (var db = new RelayChatDbContext())
            {
                totalUnread = db.Messages.Count(m =>
                    m.SenderUserId != user.UserId &&
                    !m.IsRead &&
                    !m.IsDeleted &&
                    (db.Conversations.Any(c => c.ConversationId == m.ConversationId &&
                                               (c.UserAId == user.UserId || c.UserBId == user.UserId)) ||
                     db.ChannelMembers.Any(cm => cm.ChannelId == m.ChannelId && cm.UserId == user.UserId)));
            }

            // Build response
            string typingJson = "[" +
                string.Join(",", typingNames.ConvertAll(n => "\"" + EscJson(n) + "\"")) + "]";

            ctx.Response.Write(
                $"{{\"ok\":true,\"totalUnread\":{totalUnread},\"typing\":{typingJson}}}");
        }

        private static string EscJson(string s) =>
            (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
