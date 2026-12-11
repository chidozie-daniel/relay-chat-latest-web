using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using RelayChat.Web.Data;
using RelayChat.Web.Data.Repositories;

namespace RelayChat.Web
{
    /// <summary>
    /// Streams an uploaded attachment file to an authenticated user.
    /// URL: ~/FileServe.ashx?f=uniquefilename.ext
    /// The file name is the storage name in App_Data/Uploads — never a path,
    /// never relative. Dot-dot traversal is blocked explicitly.
    /// </summary>
    public class FileServeHandler : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        // MIME map for the extensions we allow at upload time
        private static readonly System.Collections.Generic.Dictionary<string, string> MimeTypes
            = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".jpg",  "image/jpeg" },      { ".jpeg", "image/jpeg" },
            { ".png",  "image/png" },       { ".gif",  "image/gif" },
            { ".webp", "image/webp" },      { ".svg",  "image/svg+xml" },
            { ".pdf",  "application/pdf" },
            { ".doc",  "application/msword" },
            { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
            { ".xls",  "application/vnd.ms-excel" },
            { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
            { ".ppt",  "application/vnd.ms-powerpoint" },
            { ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
            { ".txt",  "text/plain" },      { ".md",   "text/plain" },
            { ".csv",  "text/csv" },
            { ".zip",  "application/zip" },
            { ".7z",   "application/x-7z-compressed" },
            { ".tar",  "application/x-tar" },
            { ".gz",   "application/gzip" }
        };

        public void ProcessRequest(HttpContext context)
        {
            // ── Auth guard ───────────────────────────────────────────────
            var authCookie = context.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (authCookie == null) { context.Response.StatusCode = 401; return; }

            FormsAuthenticationTicket ticket;
            try { ticket = FormsAuthentication.Decrypt(authCookie.Value); }
            catch { context.Response.StatusCode = 401; return; }

            if (ticket == null || ticket.Expired) { context.Response.StatusCode = 401; return; }

            var user = new UserRepository().GetByUsernameOrEmail(ticket.Name);
            if (user == null || user.IsSuspended)
            {
                context.Response.StatusCode = 403;
                return;
            }

            // ── Validate the requested file name ─────────────────────────
            string requested = context.Request.QueryString["f"] ?? "";
            // Strip any directory separators — block traversal entirely
            requested = Path.GetFileName(requested);
            if (string.IsNullOrEmpty(requested) || requested.Contains(".."))
            {
                context.Response.StatusCode = 400;
                return;
            }

            string uploadDir = context.Server.MapPath("~/App_Data/Uploads");
            string fullPath = Path.Combine(uploadDir, requested);
            if (!File.Exists(fullPath))
            {
                context.Response.StatusCode = 404;
                return;
            }

            using (var db = new RelayChatDbContext())
            {
                var attachment = db.Attachments
                    .Include(a => a.Message)
                    .FirstOrDefault(a => a.StoragePath == requested);
                if (attachment == null || attachment.Message == null || attachment.Message.IsDeleted)
                {
                    context.Response.StatusCode = 404;
                    return;
                }

                var message = attachment.Message;
                bool canAccess = false;
                if (message.ConversationId.HasValue && !message.ChannelId.HasValue)
                {
                    canAccess = db.Conversations.Any(c =>
                        c.ConversationId == message.ConversationId.Value &&
                        (c.UserAId == user.UserId || c.UserBId == user.UserId));
                }
                else if (message.ChannelId.HasValue && !message.ConversationId.HasValue)
                {
                    canAccess = db.ChannelMembers.Any(cm =>
                        cm.ChannelId == message.ChannelId.Value && cm.UserId == user.UserId);
                }

                if (!canAccess)
                {
                    context.Response.StatusCode = 404;
                    return;
                }
            }

            string ext = Path.GetExtension(requested).ToLowerInvariant();
            string mime = MimeTypes.TryGetValue(ext, out string m) ? m : "application/octet-stream";

            // Inline for images/PDFs, attachment for everything else
            bool inline = (mime.StartsWith("image/") && ext != ".svg") || mime == "application/pdf";
            string downloadName = Path.GetFileName(requested)
                .Replace("\"", "_")
                .Replace(";", "_")
                .Replace("\r", "_")
                .Replace("\n", "_");

            context.Response.ContentType = mime;
            context.Response.AddHeader("Content-Disposition",
                (inline ? "inline" : "attachment") + $"; filename=\"{downloadName}\"");
            context.Response.AddHeader("X-Content-Type-Options", "nosniff");
            context.Response.AddHeader("Cache-Control", "private, no-store");
            context.Response.TransmitFile(fullPath);
        }
    }
}
