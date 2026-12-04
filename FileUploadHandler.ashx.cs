using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using RelayChat.Web.Data;
using RelayChat.Web.Data.Repositories;
using RelayChat.Web.Models;

namespace RelayChat.Web
{
    /// <summary>
    /// HTTP handler for file attachment uploads.
    /// Accepts a multipart POST containing the file and the target conversation
    /// or channel ID, saves it to ~/App_Data/Uploads, and writes an Attachment
    /// row linked to a new Message row.
    ///
    /// Requires authentication (FormsAuthentication cookie).
    /// Max upload: 10 MB (also enforced in Web.config maxRequestLength).
    /// Allowed extensions: images, common documents, archives.
    /// </summary>
    public class FileUploadHandler : IHttpHandler, IRequiresSessionState
    {
        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt", ".md", ".csv",
            ".zip", ".7z", ".tar", ".gz"
        };

        private const long MaxBytes = 10 * 1024 * 1024; // 10 MB

        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            var response = context.Response;
            response.ContentType = "application/json";

            // ── Auth guard ───────────────────────────────────────────────
            var authCookie = context.Request.Cookies[FormsAuthentication.FormsCookieName];
            if (authCookie == null)
            {
                Fail(response, 401, "Unauthorized.");
                return;
            }

            FormsAuthenticationTicket ticket;
            try { ticket = FormsAuthentication.Decrypt(authCookie.Value); }
            catch { Fail(response, 401, "Unauthorized."); return; }

            if (ticket == null || ticket.Expired)
            {
                Fail(response, 401, "Session expired.");
                return;
            }

            var userRepo = new UserRepository();
            var currentUser = userRepo.GetByUsernameOrEmail(ticket.Name);
            if (currentUser == null || currentUser.IsSuspended)
            {
                Fail(response, 403, "Account not authorised.");
                return;
            }

            // ── Parse form fields ────────────────────────────────────────
            if (context.Request.Files.Count == 0)
            {
                Fail(response, 400, "No file received.");
                return;
            }

            var file = context.Request.Files[0];
            if (file == null || file.ContentLength == 0)
            {
                Fail(response, 400, "File is empty.");
                return;
            }

            if (file.ContentLength > MaxBytes)
            {
                Fail(response, 413, "File exceeds the 10 MB limit.");
                return;
            }

            string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
            if (!Array.Exists(AllowedExtensions, e => e == ext))
            {
                Fail(response, 415, $"File type '{ext}' is not allowed.");
                return;
            }

            // ── Determine conversation / channel ─────────────────────────
            int.TryParse(context.Request.Form["conversationId"], out int conversationId);
            int.TryParse(context.Request.Form["channelId"],      out int channelId);

            if (conversationId <= 0 && channelId <= 0)
            {
                Fail(response, 400, "No target conversation or channel specified.");
                return;
            }

            // Basic membership / ownership check
            if (channelId > 0)
            {
                var channelRepo = new ChannelRepository();
                if (!channelRepo.IsMember(channelId, currentUser.UserId))
                {
                    Fail(response, 403, "You are not a member of that channel.");
                    return;
                }
            }

            // ── Save file to disk ────────────────────────────────────────
            string uploadDir = context.Server.MapPath("~/App_Data/Uploads");
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            string safeName  = Path.GetFileNameWithoutExtension(file.FileName ?? "file")
                                   .Replace("..", "").Replace("/", "").Replace("\\", "");
            if (safeName.Length > 60) safeName = safeName.Substring(0, 60);

            string uniqueName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{safeName}{ext}";
            string diskPath   = Path.Combine(uploadDir, uniqueName);

            file.SaveAs(diskPath);

            // ── Persist Message + Attachment rows ────────────────────────
            var message = new Message
            {
                SenderUserId   = currentUser.UserId,
                ConversationId = conversationId > 0 ? (int?)conversationId : null,
                ChannelId      = channelId > 0      ? (int?)channelId      : null,
                Body           = $"[Attachment: {file.FileName}]",
                SentAt         = DateTime.UtcNow
            };

            var msgRepo = new MessageRepository();
            msgRepo.Add(message);
            // EF updates message.MessageId in-place after SaveChanges

            var attachment = new Attachment
            {
                MessageId     = message.MessageId,
                FileName      = Path.GetFileName(file.FileName ?? uniqueName),
                ContentType   = file.ContentType ?? "application/octet-stream",
                FileSize      = file.ContentLength,
                StoragePath   = uniqueName,
                FileExtension = ext,
                UploadedAt    = DateTime.UtcNow
            };

            using (var db = new RelayChatDbContext())
            {
                db.Attachments.Add(attachment);
                db.SaveChanges();
            }

            // ── Respond ──────────────────────────────────────────────────
            response.StatusCode = 200;
            response.Write($"{{\"ok\":true,\"fileName\":{JsonStr(file.FileName ?? uniqueName)}," +
                           $"\"size\":{file.ContentLength}}}");
        }

        // ── Helpers ──────────────────────────────────────────────────────

        private static void Fail(HttpResponse response, int code, string message)
        {
            response.StatusCode = code;
            response.Write($"{{\"ok\":false,\"error\":{JsonStr(message)}}}");
        }

        private static string JsonStr(string s) =>
            "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
