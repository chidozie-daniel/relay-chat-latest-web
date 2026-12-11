using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.Script.Serialization;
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

            string originalFileName = Path.GetFileName(file.FileName ?? "");
            if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > 255)
            {
                Fail(response, 400, "The file name is invalid or too long.");
                return;
            }

            // ── Determine conversation / channel ─────────────────────────
            string rawConversationId = context.Request.Form["conversationId"];
            string rawChannelId = context.Request.Form["channelId"];
            bool hasConversation = !string.IsNullOrWhiteSpace(rawConversationId);
            bool hasChannel = !string.IsNullOrWhiteSpace(rawChannelId);
            int conversationId = 0;
            int channelId = 0;

            if (hasConversation == hasChannel ||
                (hasConversation && (!int.TryParse(rawConversationId, out conversationId) || conversationId <= 0)) ||
                (hasChannel && (!int.TryParse(rawChannelId, out channelId) || channelId <= 0)))
            {
                Fail(response, 400, "Specify exactly one valid conversation or channel.");
                return;
            }

            if (hasConversation)
            {
                var conversation = new ConversationRepository().GetById(conversationId);
                if (conversation == null ||
                    (conversation.UserAId != currentUser.UserId &&
                     conversation.UserBId != currentUser.UserId))
                {
                    Fail(response, 403, "You are not a participant in that conversation.");
                    return;
                }
            }
            else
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

            string safeName  = Path.GetFileNameWithoutExtension(originalFileName)
                                   .Replace("..", "").Replace("/", "").Replace("\\", "");
            safeName = System.Text.RegularExpressions.Regex.Replace(safeName, @"[^a-zA-Z0-9_-]", "_");
            if (safeName.Length > 60) safeName = safeName.Substring(0, 60);

            string uniqueName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{safeName}{ext}";
            string diskPath   = Path.Combine(uploadDir, uniqueName);

            var message = new Message
            {
                SenderUserId   = currentUser.UserId,
                ConversationId = conversationId > 0 ? (int?)conversationId : null,
                ChannelId      = channelId > 0      ? (int?)channelId      : null,
                Body           = $"[Attachment: {originalFileName}]",
                SentAt         = DateTime.UtcNow
            };

            try
            {
                file.SaveAs(diskPath);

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

                    db.Attachments.Add(new Attachment
                    {
                        MessageId = message.MessageId,
                        FileName = originalFileName,
                        ContentType = string.IsNullOrWhiteSpace(file.ContentType) || file.ContentType.Length > 100
                            ? "application/octet-stream"
                            : file.ContentType,
                        FileSize = file.ContentLength,
                        StoragePath = uniqueName,
                        FileExtension = ext,
                        UploadedAt = DateTime.UtcNow
                    });
                    db.SaveChanges();
                    transaction.Commit();
                }
            }
            catch
            {
                try
                {
                    if (File.Exists(diskPath))
                        File.Delete(diskPath);
                }
                catch (IOException cleanupError)
                {
                    System.Diagnostics.Trace.TraceError(
                        "Could not remove incomplete attachment upload {0}: {1}", diskPath, cleanupError);
                }
                catch (UnauthorizedAccessException cleanupError)
                {
                    System.Diagnostics.Trace.TraceError(
                        "Could not remove incomplete attachment upload {0}: {1}", diskPath, cleanupError);
                }

                throw;
            }

            // ── Respond ──────────────────────────────────────────────────
            response.StatusCode = 200;
            response.Write($"{{\"ok\":true,\"fileName\":{JsonStr(originalFileName)}," +
                           $"\"size\":{file.ContentLength}}}");
        }

        // ── Helpers ──────────────────────────────────────────────────────

        private static void Fail(HttpResponse response, int code, string message)
        {
            response.StatusCode = code;
            response.Write($"{{\"ok\":false,\"error\":{JsonStr(message)}}}");
        }

        private static string JsonStr(string s) =>
            new JavaScriptSerializer().Serialize(s ?? string.Empty);
    }
}
