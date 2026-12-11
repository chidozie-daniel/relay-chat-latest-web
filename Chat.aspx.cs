using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Security;
using System.Web.UI;
using RelayChat.Web.Common;
using RelayChat.Web.Data.Repositories;
using RelayChat.Web.Models;

namespace RelayChat.Web
{
    /// <summary>
    /// Main chat workspace. Inherits SecurePage — auth guard runs before
    /// Page_Load, guaranteeing CurrentUser is always populated.
    /// </summary>
    public partial class Chat : SecurePage
    {
        private sealed class NotificationItem
        {
            public string FromName { get; set; }
            public string SenderInitials { get; set; }
            public string SenderColor { get; set; }
            public string PreviewText { get; set; }
            public string TimeAgo { get; set; }
            public bool IsRead { get; set; }
            public string ConvoType { get; set; }
            public string ConvoId { get; set; }
            public DateTime SentAt { get; set; }
            public int MessageId { get; set; }
            public bool IsMention { get; set; }
        }

        /* ── State exposed to the markup repeaters ──────────────────── */
        public int  SelectedConversationId { get; private set; }
        public int  SelectedChannelId      { get; private set; }
        public bool IsChannel              { get; private set; }

        /* ── ViewState key for thread context ───────────────────────── */
        private int ThreadParentMessageId
        {
            get => ViewState["ThreadParentMessageId"] != null ? (int)ViewState["ThreadParentMessageId"] : 0;
            set => ViewState["ThreadParentMessageId"] = value;
        }

        /* ── Repositories (composed per-request) ────────────────────── */
        private readonly IConversationRepository  _convos       = new ConversationRepository();
        private readonly IChannelRepository       _channels     = new ChannelRepository();
        private readonly IMessageRepository       _messages     = new MessageRepository();
        private readonly IUserRepository          _users        = new UserRepository();
        private readonly IReactionRepository      _reactions    = new ReactionRepository();
        private readonly IAuditLogRepository      _auditLogs    = new AuditLogRepository();
        private readonly IPinnedMessageRepository _pinnedMsgs   = new PinnedMessageRepository();
        private readonly IUserBlockRepository     _userBlocks   = new UserBlockRepository();
        private readonly IMentionRepository       _mentions     = new MentionRepository();
        private readonly IMessageEditRepository   _messageEdits = new MessageEditRepository();

        /* ── Page lifecycle ─────────────────────────────────────────── */
        protected void Page_Load(object sender, EventArgs e)
        {
            Session["PresenceUserId"] = CurrentUser.UserId;
            lnkAdmin.Visible = IsAdministrator(CurrentUser);
            lnkAdmin.NavigateUrl = ResolveUrl("~/Admin/AdminDashboard.aspx");

            var scriptManager = ScriptManager.GetCurrent(Page);
            if (scriptManager != null)
            {
                scriptManager.RegisterAsyncPostBackControl(btnLoadConvo);
                scriptManager.RegisterAsyncPostBackControl(btnSend);
                scriptManager.RegisterAsyncPostBackControl(btnEditMsg);
                scriptManager.RegisterAsyncPostBackControl(btnPinMsg);
                scriptManager.RegisterAsyncPostBackControl(btnFlagMsg);
                scriptManager.RegisterAsyncPostBackControl(btnBlockUser);
                scriptManager.RegisterAsyncPostBackControl(btnInviteToChannel);
                scriptManager.RegisterAsyncPostBackControl(btnAddChannelMember);
                scriptManager.RegisterAsyncPostBackControl(btnRemoveChannelMember);
                scriptManager.RegisterAsyncPostBackControl(btnHideConversation);
                scriptManager.RegisterAsyncPostBackControl(btnLeaveChannel);
                scriptManager.RegisterAsyncPostBackControl(btnTransferChannelOwner);
                scriptManager.RegisterAsyncPostBackControl(btnSaveUserSettings);
            }

            if (!IsPostBack)
            {
                BindCurrentUser();
                BindRail();
                BindNotifications();
                BindUserSearch("");
            }
        }

        private void BindCurrentUser()
        {
            hfCurrentUserId.Value       = CurrentUser.UserId.ToString();
            hfCurrentUserName.Value     = CurrentUser.DisplayName;
            hfCurrentUserInitials.Value = CurrentUser.GetInitials();
            hfCurrentUserColor.Value    = CurrentUser.GetAvatarColor();
            hfCurrentUserRole.Value     = CurrentUser.Role;

            litFooterName.Text    = System.Web.HttpUtility.HtmlEncode(CurrentUser.DisplayName);
            litFooterAvatar.Text  = $@"<div class=""avatar"" style=""width:36px;height:36px;background:{CurrentUser.GetAvatarColor()};font-size:.85rem;"">{CurrentUser.GetInitials()}</div>";

            // Pre-fill settings fields
            txtSetDisplayName.Text = CurrentUser.DisplayName;
            txtSetStatus.Text      = CurrentUser.StatusMessage ?? "";

            // Load persisted user settings
            using (var db = new Data.RelayChatDbContext())
            {
                var settings = db.UserSettings.FirstOrDefault(s => s.UserId == CurrentUser.UserId);
                if (settings == null)
                {
                    settings = new UserSetting { UserId = CurrentUser.UserId };
                    db.UserSettings.Add(settings);
                    db.SaveChanges();
                }
                // Surface settings for the UI toggles via hidden field
                hfUserSettings.Value = SerializeSettings(settings);
            }
        }

        private static string SerializeSettings(UserSetting s)
        {
            // Hand-build a compact JSON object to avoid a Newtonsoft dependency
            return $"{{\"emailNotifications\":{s.EmailNotifications.ToString().ToLower()}," +
                   $"\"pushNotifications\":{s.PushNotifications.ToString().ToLower()}," +
                   $"\"showReadReceipts\":{s.ShowReadReceipts.ToString().ToLower()}," +
                   $"\"showTypingIndicator\":{s.ShowTypingIndicator.ToString().ToLower()}," +
                   $"\"theme\":\"{System.Web.HttpUtility.JavaScriptStringEncode(s.Theme ?? "system")}\"," +
                   $"\"toasts\":{s.ToastNotifications.ToString().ToLower()}," +
                   $"\"sound\":{s.SoundAlerts.ToString().ToLower()}," +
                   $"\"mentions\":{s.MentionsOnly.ToString().ToLower()}," +
                   $"\"fontSize\":\"{System.Web.HttpUtility.JavaScriptStringEncode(s.FontSize ?? "1")}\"," +
                   $"\"compact\":{s.CompactMode.ToString().ToLower()}," +
                   $"\"receipts\":{s.ShowReadReceipts.ToString().ToLower()}," +
                   $"\"onlinestatus\":{s.ShowOnlineStatus.ToString().ToLower()}," +
                   $"\"previews\":{s.MessagePreviewsInNotifications.ToString().ToLower()}}}";
        }

        private static bool IsAdministrator(User user)
        {
            return user != null &&
                string.Equals((user.Role ?? string.Empty).Trim(), "Administrator",
                    StringComparison.OrdinalIgnoreCase);
        }

        /* ── Rail binding ───────────────────────────────────────────── */
        private void BindRail()
        {
            // DMs
            var convos = _convos.GetByUser(CurrentUser.UserId);
            var dmItems = convos.Select(c =>
            {
                var other = c.UserAId == CurrentUser.UserId ? c.UserB : c.UserA;
                var msgs  = _messages.GetByConversation(c.ConversationId);
                var last  = msgs.LastOrDefault();
                // Unread = messages from others that are newer than last-seen
                int unread = msgs.Count(m => m.SenderUserId != CurrentUser.UserId && !m.IsRead);
                return new
                {
                    ConversationId     = c.ConversationId,
                    OtherUser          = other,
                    OtherUserInitials  = other?.GetInitials()   ?? "?",
                    OtherUserColor     = other?.GetAvatarColor() ?? "#5B5FEF",
                    LastMessageTime    = last != null ? last.GetFormattedTime() : "",
                    LastMessagePreview = last != null ? TruncatePreview(last.GetDisplayBody()) : "No messages yet",
                    UnreadCount        = unread
                };
            }).ToList();
            rptDMs.DataSource = dmItems;
            rptDMs.DataBind();

            // Channels
            var channels = _channels.GetByMember(CurrentUser.UserId);
            var chItems = channels.Select(ch =>
            {
                var msgs  = _messages.GetByChannel(ch.ChannelId);
                var last  = msgs.LastOrDefault();
                int unread = msgs.Count(m => m.SenderUserId != CurrentUser.UserId && !m.IsRead);
                return new
                {
                    ChannelId          = ch.ChannelId,
                    Name               = ch.Name,
                    Icon               = ch.Icon ?? "💬",
                    LastMessageTime    = last != null ? last.GetFormattedTime() : "",
                    LastMessagePreview = last != null ? TruncatePreview(last.GetDisplayBody()) : "No messages yet",
                    UnreadCount        = unread
                };
            }).ToList();
            rptChannels.DataSource = chItems;
            rptChannels.DataBind();
        }

        private static string TruncatePreview(string s) =>
            s.Length > 60 ? s.Substring(0, 57) + "…" : s;

        /* ── Notification binding ────────────────────────────────────── */
        private void BindNotifications()
        {
            // Pull recent unread messages addressed to the current user from
            // conversations and channels they're a member of.
            var notifItems = new List<NotificationItem>();

            // DM notifications
            foreach (var c in _convos.GetByUser(CurrentUser.UserId))
            {
                var msgs = _messages.GetByConversation(c.ConversationId)
                    .Where(m => m.SenderUserId != CurrentUser.UserId && !m.IsRead)
                    .OrderByDescending(m => m.SentAt)
                    .Take(3);
                var other = c.UserAId == CurrentUser.UserId ? c.UserB : c.UserA;
                foreach (var m in msgs)
                {
                    notifItems.Add(new NotificationItem
                    {
                        FromName       = other?.DisplayName ?? "Someone",
                        SenderInitials = other?.GetInitials() ?? "?",
                        SenderColor    = other?.GetAvatarColor() ?? "#5B5FEF",
                        PreviewText    = TruncatePreview(m.GetDisplayBody()),
                        TimeAgo        = GetTimeAgo(m.SentAt),
                        IsRead         = false,
                        ConvoType      = "dm",
                        ConvoId        = c.ConversationId.ToString(),
                        SentAt         = m.SentAt,
                        MessageId      = m.MessageId,
                        IsMention      = false
                    });
                }
            }

            // Channel notifications
            foreach (var ch in _channels.GetByMember(CurrentUser.UserId))
            {
                var msgs = _messages.GetByChannel(ch.ChannelId)
                    .Where(m => m.SenderUserId != CurrentUser.UserId && !m.IsRead)
                    .OrderByDescending(m => m.SentAt)
                    .Take(2);
                foreach (var m in msgs)
                {
                    var sender = m.Sender;
                    notifItems.Add(new NotificationItem
                    {
                        FromName       = "#" + ch.Name,
                        SenderInitials = sender?.GetInitials() ?? "?",
                        SenderColor    = sender?.GetAvatarColor() ?? "#5B5FEF",
                        PreviewText    = (sender?.DisplayName?.Split(' ')[0] ?? "Someone") + ": " + TruncatePreview(m.GetDisplayBody()),
                        TimeAgo        = GetTimeAgo(m.SentAt),
                        IsRead         = false,
                        ConvoType      = "channel",
                        ConvoId        = ch.ChannelId.ToString(),
                        SentAt         = m.SentAt,
                        MessageId      = m.MessageId,
                        IsMention      = !string.IsNullOrEmpty(CurrentUser.Username) &&
                            m.GetDisplayBody().IndexOf("@" + CurrentUser.Username, StringComparison.OrdinalIgnoreCase) >= 0
                    });
                }
            }

            // Sort newest first, cap at 20
            notifItems = notifItems.OrderByDescending(x => x.SentAt).Take(20).ToList();

            rptNotifs.DataSource = notifItems;
            rptNotifs.DataBind();

            bool hasUnread = notifItems.Count > 0;
            pnlNoNotifications.Visible = true;
            pnlNoNotifications.Style["display"] = hasUnread ? "none" : string.Empty;
            ScriptManager.RegisterStartupScript(upNotifs, GetType(), "notifDot",
                $"document.getElementById('notifDot').style.display = '{(hasUnread ? "block" : "none")}';", true);
        }

        private static string GetTimeAgo(DateTime utc)
        {
            var diff = DateTime.UtcNow - utc;
            if (diff.TotalMinutes < 1)  return "just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours   < 24) return $"{(int)diff.TotalHours}h ago";
            return $"{(int)diff.TotalDays}d ago";
        }

        /* ── Load conversation (triggered by JS __doPostBack) ───────── */
        protected void btnLoadConvo_Click(object sender, EventArgs e)
        {
            string arg = Request.Form["__EVENTARGUMENT"] ?? "";

            if (!ParseConvoArg(arg))
            {
                // Parse failed — force the UpdatePanel to re-render so the
                // skeleton injected by JS gets replaced by the panel's HTML.
                upMessages.Update();
                return;
            }

            MarkConversationRead();
            BindMessages();
            BindInfoPanel();
            UpdateConvoHeader();
            BindRail();
            BindNotifications();
            tmrRefresh.Enabled = true;
            upMessages.Update();
            upRail.Update();
            upInfoPanel.Update();
            upNotifs.Update();

            if (SelectedConversationId > 0 || SelectedChannelId > 0)
                RegisterConversationActivation(
                    IsChannel ? "channel" : "dm",
                    IsChannel ? SelectedChannelId : SelectedConversationId,
                    "activateLoadedConversation");
        }

        private bool ParseConvoArg(string arg)
        {
            // Read directly from raw form post — bypasses ViewState entirely.
            string type = (Request.Form[hfSelectedConvoType.UniqueID] ?? "").Trim();
            string rawId = (Request.Form[hfSelectedConvoId.UniqueID]  ?? "").Trim();
            int id;

            if (string.IsNullOrEmpty(type) || !int.TryParse(rawId, out id) || id <= 0)
            {
                // Fallback: __EVENTARGUMENT is "type_id", split on first underscore.
                int sep = (arg ?? "").IndexOf('_');
                if (sep < 1) return false;
                type = arg.Substring(0, sep);
                if (!int.TryParse(arg.Substring(sep + 1), out id) || id <= 0)
                    return false;
            }

            if (type == "dm")
            {
                var conversation = _convos.GetById(id);
                if (conversation == null ||
                    (conversation.UserAId != CurrentUser.UserId &&
                     conversation.UserBId != CurrentUser.UserId))
                    return false;

                SelectedConversationId = id;
                SelectedChannelId      = 0;
                IsChannel              = false;
                _convos.RestoreForUser(id, CurrentUser.UserId);
                ViewState["SelectedConversationId"] = id;
                ViewState["SelectedChannelId"]      = 0;
                ViewState["IsChannel"]              = false;
            }
            else if (type == "channel")
            {
                if (!_channels.IsMember(id, CurrentUser.UserId))
                    return false;

                SelectedConversationId = 0;
                SelectedChannelId      = id;
                IsChannel              = true;
                ViewState["SelectedConversationId"] = 0;
                ViewState["SelectedChannelId"]      = id;
                ViewState["IsChannel"]              = true;
            }
            else
            {
                return false;
            }

            return true;
        }

        private void RestoreConvoState()
        {
            if (ViewState["IsChannel"] != null)
                IsChannel = (bool)ViewState["IsChannel"];
            if (ViewState["SelectedConversationId"] != null)
                SelectedConversationId = (int)ViewState["SelectedConversationId"];
            if (ViewState["SelectedChannelId"] != null)
                SelectedChannelId = (int)ViewState["SelectedChannelId"];
        }

        /// <summary>Mark all unread messages in the current conversation as read.</summary>
        private void MarkConversationRead()
        {
            if (IsChannel)
                _messages.MarkChannelRead(SelectedChannelId, CurrentUser.UserId);
            else
                _messages.MarkConversationRead(SelectedConversationId, CurrentUser.UserId);
        }

        /* ── Message binding ────────────────────────────────────────── */
        private void BindMessages()
        {
            List<Message> messages;
            if (IsChannel)
                messages = _messages.GetByChannel(SelectedChannelId);
            else
                messages = _messages.GetByConversation(SelectedConversationId);

            var items = new List<object>();
            int? prevSender = null;
            foreach (var m in messages)
            {
                bool tight      = prevSender.HasValue && prevSender.Value == m.SenderUserId;
                int  replyCount = _messages.GetReplies(m.MessageId).Count;

                // Load any attachment on this message
                string attachmentHtml = m.IsDeleted
                    ? ""
                    : BuildAttachmentHtml(m.MessageId, m.SenderUserId == CurrentUser.UserId);

                items.Add(new
                {
                    MessageId      = m.MessageId,
                    IsOwn          = m.SenderUserId == CurrentUser.UserId,
                    SenderName     = m.Sender?.DisplayName ?? "Unknown",
                    SenderInitials = m.Sender?.GetInitials() ?? "?",
                    SenderColor    = m.Sender?.GetAvatarColor() ?? "#5B5FEF",
                    DisplayBody    = m.GetDisplayBody(),
                    FormattedTime  = m.GetFormattedTime(),
                    IsDeleted      = m.IsDeleted,
                    IsEdited       = m.IsEdited,
                    IsRead         = m.IsRead,
                    IsTight        = tight,
                    ReplyCount     = replyCount,
                    IsFlagged      = m.IsFlagged,
                    AttachmentHtml = attachmentHtml
                });
                prevSender = m.SenderUserId;
            }

            rptMessages.DataSource = items;
            rptMessages.DataBind();
        }

        /// <summary>
        /// Returns an HTML attachment card for a message if it has an attachment,
        /// or an empty string if it has none.
        /// </summary>
        private string BuildAttachmentHtml(int messageId, bool isOwn)
        {
            Attachment att = null;
            using (var db = new Data.RelayChatDbContext())
            {
                att = db.Attachments.FirstOrDefault(a => a.MessageId == messageId);
            }
            if (att == null) return "";

            string ext   = (att.FileExtension ?? "").TrimStart('.').ToUpperInvariant();
            bool   isImg = IsImageExtension(att.FileExtension);
            string url   = ResolveUrl($"~/FileServeHandler.ashx?f={Uri.EscapeDataString(att.StoragePath)}");
            string sizeLabel = FormatFileSize(att.FileSize);

            if (isImg)
            {
                return $@"<div class=""attachment-card img-attachment"">
  <img src=""{url}"" alt=""{System.Web.HttpUtility.HtmlAttributeEncode(att.FileName)}""
       style=""max-width:280px;max-height:200px;border-radius:10px;display:block;cursor:pointer;""
       onclick=""window.open('{url}','_blank')"" />
  <div style=""font-size:.7rem;color:{(isOwn ? "rgba(255,255,255,.7)" : "var(--ash-400)")};margin-top:.3rem;"">{System.Web.HttpUtility.HtmlEncode(att.FileName)} · {sizeLabel}</div>
</div>";
            }

            // Icon colour per category
            string iconBg = GetAttachmentIconColor(ext);

            return $@"<a href=""{url}"" target=""_blank"" class=""attachment-card"" style=""text-decoration:none;"">
  <div class=""attachment-ico"" style=""background:{iconBg}"">{ext}</div>
  <div style=""min-width:0;"">
    <div style=""font-size:.78rem;font-weight:600;color:{(isOwn ? "#fff" : "var(--ash-800)")};overflow:hidden;text-overflow:ellipsis;white-space:nowrap;max-width:180px;"">{System.Web.HttpUtility.HtmlEncode(att.FileName)}</div>
    <div style=""font-size:.68rem;color:{(isOwn ? "rgba(255,255,255,.65)" : "var(--ash-400)")}"">{sizeLabel}</div>
  </div>
  <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""{(isOwn ? "rgba(255,255,255,.8)" : "var(--ash-400)")}"" stroke-width=""2"" style=""flex-shrink:0;margin-left:auto;""><path d=""M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4""/><polyline points=""7 10 12 15 17 10""/><line x1=""12"" y1=""15"" x2=""12"" y2=""3""/></svg>
</a>";
        }

        private static string GetAttachmentIconColor(string ext)
        {
            switch (ext)
            {
                case "PDF":  return "#EF4B5F";
                case "DOC":
                case "DOCX": return "#2B6CBF";
                case "XLS":
                case "XLSX": return "#1D7A4A";
                case "ZIP":
                case "7Z":   return "#F0A63E";
                case "TXT":  return "#6C6C82";
                default:     return "#5B5FEF";
            }
        }

        private static bool IsImageExtension(string ext)
        {
            if (string.IsNullOrEmpty(ext)) return false;
            ext = ext.ToLowerInvariant().TrimStart('.');
            return ext == "jpg" || ext == "jpeg" || ext == "png" ||
                   ext == "gif" || ext == "webp" || ext == "svg";
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024)        return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.#") + " KB";
            return (bytes / (1024.0 * 1024)).ToString("0.#") + " MB";
        }

        /* ── Hover bar builder (called from markup) ─────────────────── */
        protected string BuildHoverBar(int messageId, bool isOwn)
        {
            string editBtn = isOwn
                ? $@"<button type=""button"" class=""msg-hover-edit"" data-msgid=""{messageId}"" title=""Edit"" aria-label=""Edit message"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><path d=""M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7""/><path d=""M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5Z""/></svg>
  </button>"
                : "";

            string flagBtn = !isOwn
                ? $@"<button type=""button"" class=""msg-hover-flag"" data-msgid=""{messageId}"" title=""Report"" aria-label=""Report message"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><path d=""M4 15s1-1 4-1 5 2 8 2 4-1 4-1V3s-1 1-4 1-5-2-8-2-4 1-4 1z""/><line x1=""4"" y1=""22"" x2=""4"" y2=""15""/></svg>
  </button>"
                : "";

            return $@"
<div class=""msg-hover-bar"">
  <button type=""button"" class=""msg-hover-react"" data-msgid=""{messageId}"" title=""React"" aria-label=""Add reaction"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><circle cx=""12"" cy=""12"" r=""10""/><path d=""M8 14s1.5 2 4 2 4-2 4-2""/><line x1=""9"" y1=""9"" x2=""9.01"" y2=""9""/><line x1=""15"" y1=""9"" x2=""15.01"" y2=""9""/></svg>
  </button>
  <button type=""button"" class=""msg-hover-reply"" data-msgid=""{messageId}"" title=""Reply in thread"" aria-label=""Reply in thread"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2""><polyline points=""9 14 4 9 9 4""/><path d=""M20 20v-7a4 4 0 0 0-4-4H4""/></svg>
  </button>
  <button type=""button"" class=""msg-hover-pin"" data-msgid=""{messageId}"" title=""Pin message"" aria-label=""Pin message"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><path d=""M12 17v5""/><path d=""M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7h1a2 2 0 0 0 0-4H8a2 2 0 0 0 0 4h1z""/></svg>
  </button>
  {editBtn}
  {flagBtn}
  <button type=""button"" class=""msg-hover-more"" data-msgid=""{messageId}"" data-own=""{(isOwn ? "true" : "false")}"" title=""More"" aria-label=""More message options"">
    <svg width=""14"" height=""14"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><circle cx=""12"" cy=""12"" r=""1""/><circle cx=""19"" cy=""12"" r=""1""/><circle cx=""5"" cy=""12"" r=""1""/></svg>
  </button>
</div>";
        }

        /* ── Thread link builder (called from markup) ───────────────── */
        protected string BuildThreadLink(int messageId, int replyCount)
        {
            string label = replyCount + (replyCount == 1 ? " reply" : " replies") + " in thread";
            return $@"<button type=""button"" class=""thread-link"" onclick=""openThread({messageId})"">
  <svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.4""><polyline points=""9 14 4 9 9 4""/><path d=""M20 20v-7a4 4 0 0 0-4-4H4""/></svg>
  {System.Web.HttpUtility.HtmlEncode(label)}</button>";
        }

        /* ── Read-tick builder (called from markup) ─────────────────── */
        protected string BuildReadTick(bool isRead)
        {
            string color = isRead ? "var(--signal-500)" : "var(--ash-300)";
            return $@"<svg width=""13"" height=""13"" viewBox=""0 0 24 24"" fill=""none"" stroke=""{color}"" stroke-width=""2.5"" title=""{(isRead ? "Read" : "Delivered")}"">
  <path d=""m3 12 5 5L21 4""/><path d=""m3 17 5 5""/>
</svg>";
        }

        /* ── Reactions builder (called from markup) ─────────────────── */
        protected string BuildReactionsHtml(int messageId)
        {
            var reactions = _reactions.GetByMessage(messageId);
            if (reactions == null || !reactions.Any()) return "";

            var grouped = reactions
                .GroupBy(r => r.Emoji)
                .Select(g => new { Emoji = g.Key, Count = g.Count(), Mine = g.Any(r => r.UserId == CurrentUser.UserId) });

            var pills = string.Join("", grouped.Select(g =>
                $@"<button type=""button"" class=""reaction-pill {(g.Mine ? "mine" : "")}"" onclick=""postReaction({messageId}, '{System.Web.HttpUtility.JavaScriptStringEncode(g.Emoji)}')"" title=""{g.Count} {(g.Count == 1 ? "reaction" : "reactions")}"">
  {g.Emoji} <span>{g.Count}</span>
</button>"));

            return $@"<div class=""reactions"">
{pills}
<button type=""button"" class=""reaction-add-btn msg-hover-react"" data-msgid=""{messageId}"" title=""Add reaction"">+</button>
</div>";
        }

        /* ── React button postback ───────────────────────────────────── */
        protected void btnReact_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            string arg = Request.Form["__EVENTARGUMENT"] ?? "";
            // arg format: "msgId_emoji" but emoji may contain underscores — split on first _ only
            int sep = arg.IndexOf('_');
            if (sep < 0) return;
            if (!int.TryParse(arg.Substring(0, sep), out int msgId)) return;
            string emoji = arg.Substring(sep + 1);

            // We also accept the hidden fields approach for reliability
            string hdnMsgId  = Request.Form["hdnReactMsgId"]  ?? msgId.ToString();
            string hdnEmoji  = Request.Form["hdnReactEmoji"]  ?? emoji;
            if (int.TryParse(hdnMsgId, out int realMsgId) && !string.IsNullOrEmpty(hdnEmoji))
            {
                msgId = realMsgId;
                emoji = hdnEmoji;
            }

            _reactions.Toggle(msgId, CurrentUser.UserId, emoji);
            BindMessages();
            upMessages.Update();
        }

        /* ── Delete (soft) message postback ─────────────────────────── */
        protected void btnDeleteMsg_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            int msgId;
            if (!int.TryParse(Request.Form["hdnDeleteMsgId"] ?? "", out msgId) || msgId <= 0) return;

            var msg = _messages.GetById(msgId);
            if (msg == null || msg.SenderUserId != CurrentUser.UserId) return; // only own messages

            _messages.MarkDeleted(msgId);
            BindMessages();
            BindRail();
            BindNotifications();
            upMessages.Update();
            upRail.Update();
            upNotifs.Update();
        }

        /* ── Edit message postback ───────────────────────────────────── */
        protected void btnEditMsg_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!int.TryParse(Request.Form["hdnEditMsgId"] ?? "", out int msgId) || msgId <= 0) return;
            string newBody = (Request.Form["hdnEditMsgBody"] ?? "").Trim();
            if (string.IsNullOrEmpty(newBody)) return;

            var msg = _messages.GetById(msgId);
            if (msg == null || msg.SenderUserId != CurrentUser.UserId || msg.IsDeleted) return;

            _messages.Edit(msgId, newBody);
            BindMessages();
            upMessages.Update();
        }

        /* ── Pin / unpin message postback ────────────────────────────── */
        protected void btnPinMsg_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!int.TryParse(Request.Form["hdnPinMsgId"] ?? "", out int msgId) || msgId <= 0) return;

            int? channelId = IsChannel && SelectedChannelId > 0 ? (int?)SelectedChannelId : null;
            int? convoId   = !IsChannel && SelectedConversationId > 0 ? (int?)SelectedConversationId : null;

            if (_pinnedMsgs.IsPinned(channelId, convoId, msgId))
            {
                // Find and unpin
                var list = channelId.HasValue
                    ? _pinnedMsgs.GetByChannel(channelId.Value)
                    : _pinnedMsgs.GetByConversation(convoId.Value);
                var existing = list.FirstOrDefault(p => p.MessageId == msgId);
                if (existing != null) _pinnedMsgs.Remove(existing.PinnedMessageId);
            }
            else
            {
                _pinnedMsgs.Add(new PinnedMessage
                {
                    ChannelId      = channelId,
                    ConversationId = convoId,
                    MessageId      = msgId,
                    PinnedByUserId = CurrentUser.UserId,
                    PinnedAt       = DateTime.UtcNow
                });
            }

            BindInfoPanel();
            upInfoPanel.Update();
        }

        /* ── Flag / report message postback ──────────────────────────── */
        protected void btnFlagMsg_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!int.TryParse(Request.Form["hdnFlagMsgId"] ?? "", out int msgId) || msgId <= 0) return;

            var msg = _messages.GetById(msgId);
            if (msg == null || msg.SenderUserId == CurrentUser.UserId) return; // can't self-report

            _messages.Flag(msgId);

            _auditLogs.Add(new AuditLog
            {
                ActorUserId = CurrentUser.UserId,
                Action      = "Flagged",
                EntityType  = "Message",
                EntityId    = msgId,
                Details     = "User reported message for moderation",
                IpAddress   = Request.UserHostAddress,
                CreatedAt   = DateTime.UtcNow
            });

            ScriptManager.RegisterStartupScript(upMessages, GetType(), "flaggedToast",
                "showToast('Message reported','Thanks — a moderator will review it shortly.','var(--warn)');", true);
            upMessages.Update();
        }

        /* ── Block / unblock user postback ───────────────────────────── */
        protected void btnBlockUser_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(Request.Form["hdnBlockUserId"] ?? "", out int targetId) || targetId <= 0) return;
            if (targetId == CurrentUser.UserId) return;

            var existing = _userBlocks.GetByUsers(CurrentUser.UserId, targetId);
            string toastMsg;
            if (existing != null)
            {
                _userBlocks.Remove(existing.UserBlockId);
                toastMsg = "User unblocked.";
            }
            else
            {
                _userBlocks.Add(new UserBlock
                {
                    BlockerUserId = CurrentUser.UserId,
                    BlockedUserId = targetId,
                    CreatedAt     = DateTime.UtcNow
                });
                toastMsg = "User blocked. They can no longer send you DMs.";
            }

            // Refresh info panel to reflect new block state
            RestoreConvoState();
            BindInfoPanel();
            BindRail();
            upInfoPanel.Update();
            upRail.Update();

            string escapedMsg = System.Web.HttpUtility.JavaScriptStringEncode(toastMsg);
            ScriptManager.RegisterStartupScript(upInfoPanel, GetType(), "blockToast",
                $"showToast('Block status','{escapedMsg}');", true);
        }

        /* ── Invite user to channel postback ──────────────────────────── */
        protected void btnInviteToChannel_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!IsChannel || SelectedChannelId <= 0) return;
            if (!int.TryParse(Request.Form["hdnInviteUserId"] ?? "", out int inviteeId) || inviteeId <= 0) return;

            // Only channel owner or members can invite
            if (!_channels.IsMember(SelectedChannelId, CurrentUser.UserId)) return;

            // Already a member?
            if (_channels.IsMember(SelectedChannelId, inviteeId))
            {
                ScriptManager.RegisterStartupScript(upMessages, GetType(), "inviteAlready",
                    "showToast('Already a member','That person is already in this channel.');", true);
                upMessages.Update();
                return;
            }

            _channels.AddMember(SelectedChannelId, inviteeId);

            _auditLogs.Add(new AuditLog
            {
                ActorUserId = CurrentUser.UserId,
                Action      = "InvitedToChannel",
                EntityType  = "Channel",
                EntityId    = SelectedChannelId,
                Details     = $"Invited user #{inviteeId}",
                IpAddress   = Request.UserHostAddress,
                CreatedAt   = DateTime.UtcNow
            });

            BindInfoPanel();
            upInfoPanel.Update();
            ScriptManager.RegisterStartupScript(upInfoPanel, GetType(), "invitedToast",
                "showToast('Member added','They can now see this channel.');", true);
        }

        /* ── Add channel member (owner only) ─────────────────────────── */
        protected void btnAddChannelMember_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!IsChannel || SelectedChannelId <= 0) return;

            var channel = _channels.GetById(SelectedChannelId);
            if (channel == null || channel.OwnerUserId != CurrentUser.UserId) return;

            if (!int.TryParse(Request.Form["hdnAddMemberUserId"] ?? "", out int memberId) || memberId <= 0) return;
            if (!_channels.IsMember(SelectedChannelId, memberId))
                _channels.AddMember(SelectedChannelId, memberId);

            BindInfoPanel();
            upInfoPanel.Update();
        }

        /* ── Remove channel member (owner only) ──────────────────────── */
        protected void btnRemoveChannelMember_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!IsChannel || SelectedChannelId <= 0) return;

            var channel = _channels.GetById(SelectedChannelId);
            if (channel == null || channel.OwnerUserId != CurrentUser.UserId) return;

            if (!int.TryParse(Request.Form["hdnRemoveMemberUserId"] ?? "", out int memberId) || memberId <= 0) return;
            if (memberId == CurrentUser.UserId) return; // owner can't remove themselves

            _channels.RemoveMember(SelectedChannelId, memberId);

            BindInfoPanel();
            upInfoPanel.Update();
        }

        protected void btnTransferChannelOwner_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!IsChannel || SelectedChannelId <= 0) return;

            var channel = _channels.GetById(SelectedChannelId);
            if (channel == null || channel.OwnerUserId != CurrentUser.UserId ||
                !int.TryParse(Request.Form["hdnTransferOwnerUserId"] ?? "", out int newOwnerId) ||
                !_channels.TransferOwnership(SelectedChannelId, CurrentUser.UserId, newOwnerId))
                return;

            BindInfoPanel();
            upInfoPanel.Update();
            ScriptManager.RegisterStartupScript(upInfoPanel, GetType(), "ownershipTransferred",
                "showToast('Ownership transferred','You can now leave the channel if you choose.');", true);
        }

        protected void btnHideConversation_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (IsChannel || SelectedConversationId <= 0) return;

            var conversation = _convos.GetById(SelectedConversationId);
            if (conversation == null ||
                (conversation.UserAId != CurrentUser.UserId &&
                 conversation.UserBId != CurrentUser.UserId) ||
                !_convos.HideForUser(SelectedConversationId, CurrentUser.UserId))
                return;

            ClearSelectedConversation("Conversation hidden", "Hidden from your conversation list.");
        }

        protected void btnLeaveChannel_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (!IsChannel || SelectedChannelId <= 0) return;

            var channel = _channels.GetById(SelectedChannelId);
            if (channel == null || !_channels.IsMember(SelectedChannelId, CurrentUser.UserId))
                return;

            if (channel.OwnerUserId == CurrentUser.UserId)
            {
                ScriptManager.RegisterStartupScript(upInfoPanel, GetType(), "ownerCannotLeave",
                    "showToast('Transfer ownership first','Channel owners must transfer ownership before leaving.');", true);
                upInfoPanel.Update();
                return;
            }

            _channels.RemoveMember(SelectedChannelId, CurrentUser.UserId);
            ClearSelectedConversation("Left channel", "You left the channel.");
        }

        private void ClearSelectedConversation(string toastTitle, string toastMessage)
        {
            SelectedConversationId = 0;
            SelectedChannelId = 0;
            IsChannel = false;
            ViewState["SelectedConversationId"] = 0;
            ViewState["SelectedChannelId"] = 0;
            ViewState["IsChannel"] = false;
            ThreadParentMessageId = 0;
            tmrRefresh.Enabled = false;

            rptMessages.DataSource = new List<object>();
            rptMessages.DataBind();
            litInfoPanel.Text = string.Empty;
            BindRail();
            BindNotifications();

            upMessages.Update();
            upRail.Update();
            upInfoPanel.Update();
            upNotifs.Update();

            string script = "clearConversationUI(); showToast(" +
                JsStr(toastTitle) + ", " + JsStr(toastMessage) + ");";
            ScriptManager.RegisterStartupScript(upMessages, GetType(), "clearConversationUI", script, true);
        }

        protected void btnMarkAllRead_Click(object sender, EventArgs e)
        {
            _messages.MarkAllRead(CurrentUser.UserId);

            BindRail();
            BindNotifications();
            upRail.Update();
            upNotifs.Update();
        }

        /* ── Conversation header (title/subtitle/avatar) ────────────── */
        /// <summary>
        /// The convo header lives outside the UpdatePanels, so it is updated
        /// client-side with a registered startup script rather than re-rendered.
        /// </summary>
        private void UpdateConvoHeader()
        {
            string title, subtitle, avatar;

            if (IsChannel)
            {
                var ch = _channels.GetById(SelectedChannelId);
                if (ch == null) return;
                title    = "#" + ch.Name;
                subtitle = ch.Members.Count + (ch.Members.Count == 1 ? " member" : " members");
                avatar   = "<div class=\"channel-icon\" style=\"width:38px;height:38px;\">" + System.Web.HttpUtility.HtmlEncode(ch.Icon ?? "💬") + "</div>";
            }
            else
            {
                var convo = _convos.GetById(SelectedConversationId);
                if (convo == null) return;
                var other = convo.UserAId == CurrentUser.UserId ? convo.UserB : convo.UserA;
                if (other == null) return;
                title    = other.DisplayName;
                subtitle = other.IsOnline ? "Active now" : "Offline";
                avatar   = "<div class=\"avatar\" style=\"width:38px;height:38px;background:" + other.GetAvatarColor() +
                           ";font-size:.9rem;\">" + other.GetInitials() + "</div><span class=\"presence " +
                           (other.IsOnline ? "online" : "offline") + "\"></span>";
            }

            string js =
                "document.getElementById('convoTitle').innerHTML=" + JsStr(title) + ";" +
                "document.getElementById('convoSubtitle').textContent=" + JsStr(subtitle) + ";" +
                "document.getElementById('convoAvatarWrap').innerHTML=" + JsStr(avatar) + ";";
            ScriptManager.RegisterStartupScript(upMessages, GetType(), "convoHeader", js, true);
        }

        private static string JsStr(string s) =>
            "\"" + System.Web.HttpUtility.JavaScriptStringEncode(s) + "\"";

        /* ── Info panel ─────────────────────────────────────────────── */
        private void BindInfoPanel()
        {
            if (IsChannel)
            {
                var ch = _channels.GetById(SelectedChannelId);
                if (ch == null) return;
                litInfoPanel.Text = BuildChannelInfoPanel(ch);
            }
            else
            {
                var convo = _convos.GetById(SelectedConversationId);
                if (convo == null) return;
                var other = convo.UserAId == CurrentUser.UserId ? convo.UserB : convo.UserA;
                litInfoPanel.Text = BuildUserInfoPanel(other);
            }
        }

        private string BuildUserInfoPanel(User u)
        {
            bool isBlocked = _userBlocks.IsBlocked(CurrentUser.UserId, u.UserId);
            string blockLabel = isBlocked ? "Unblock user" : "Block user";
            string blockClass = isBlocked ? "quick-action" : "quick-action danger-action";

            string sharedFiles = BuildSharedFilesSection();
            string pinnedSection = BuildPinnedSection();

            return $@"
<div class=""info-panel-head"">
  <strong class=""font-display"" style=""font-size:.9rem;"">Profile</strong>
  <button type=""button"" class=""icon-btn"" onclick=""toggleInfoPanel()"" aria-label=""Close profile panel"">
    <svg width=""16"" height=""16"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2""><path d=""M18 6 6 18M6 6l12 12""/></svg>
  </button>
</div>
<div class=""info-hero"">
  <div class=""avatar mx-auto mb-2"" style=""width:64px;height:64px;background:{u.GetAvatarColor()};font-size:1.4rem;"">{u.GetInitials()}</div>
  <h6 class=""font-display fw-bold mb-0"">{System.Web.HttpUtility.HtmlEncode(u.DisplayName)}</h6>
  <p style=""font-size:.82rem;color:var(--ash-500);margin:.15rem 0 .5rem;"">{System.Web.HttpUtility.HtmlEncode(u.StatusMessage ?? "")}</p>
  <span class=""badge-soft""><span style=""display:inline-block;width:6px;height:6px;border-radius:50%;background:{(u.IsOnline ? "var(--pulse-400)" : "var(--ash-300)")};margin-right:4px;""></span>{(u.IsOnline ? "Active now" : "Offline")}</span>
  <div class=""d-flex gap-2 justify-content-center mt-3 flex-wrap"">
    <button type=""button"" class=""quick-action"" onclick=""showToast('Voice call','Calling requires a future SignalR/WebRTC enhancement.')"">
      <svg width=""15"" height=""15"" viewBox=""0 0 24 24"" fill=""none"" stroke=""var(--signal-500)"" stroke-width=""2""><path d=""M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07A19.5 19.5 0 0 1 4.13 11.9a19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 3.08 1h3a2 2 0 0 1 2 1.72c.127.96.361 1.903.7 2.81a2 2 0 0 1-.45 2.11L8.09 8.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.907.339 1.85.573 2.81.7A2 2 0 0 1 22 16.92Z""/></svg>
      <span>Call</span>
    </button>
    <button type=""button"" class=""quick-action"" onclick=""showToast('Video call','Video calling is a planned enhancement.')"">
      <svg width=""15"" height=""15"" viewBox=""0 0 24 24"" fill=""none"" stroke=""var(--signal-500)"" stroke-width=""2""><path d=""m23 7-7 5 7 5V7Z""/><rect x=""1"" y=""5"" width=""15"" height=""14"" rx=""2""/></svg>
      <span>Video</span>
    </button>
    <button type=""button"" class=""{blockClass}"" onclick=""blockUser({u.UserId})"">
      <svg width=""15"" height=""15"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><circle cx=""12"" cy=""12"" r=""10""/><line x1=""4.93"" y1=""4.93"" x2=""19.07"" y2=""19.07""/></svg>
      <span>{blockLabel}</span>
    </button>
  </div>
</div>
{pinnedSection}
{sharedFiles}";
        }

        private string BuildChannelInfoPanel(Channel ch)
        {
            bool isOwner = ch.OwnerUserId == CurrentUser.UserId;

            var memberRows = string.Join("", ch.Members.Select(m =>
            {
                string transferBtn = isOwner && m.UserId != CurrentUser.UserId
                    ? $@"<button type=""button"" class=""icon-btn"" style=""width:24px;height:24px;color:var(--signal-500);"" onclick=""transferChannelOwnership({m.UserId})"" title=""Transfer ownership"" aria-label=""Transfer ownership to {System.Web.HttpUtility.HtmlAttributeEncode(m.User?.DisplayName ?? "member")}"">
  <svg width=""13"" height=""13"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2""><path d=""m12 3 2.8 5.7 6.2.9-4.5 4.4 1.1 6.2-5.6-3-5.6 3 1.1-6.2L3 9.6l6.2-.9L12 3Z""/></svg></button>"
                    : "";
                string removeBtn = isOwner && m.UserId != CurrentUser.UserId
                    ? $@"<button type=""button"" class=""icon-btn"" style=""width:24px;height:24px;color:var(--danger);"" onclick=""removeChannelMember({m.UserId})"" title=""Remove member"">
  <svg width=""12"" height=""12"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.5""><path d=""M18 6 6 18M6 6l12 12""/></svg></button>"
                    : "";
                return $@"
<div class=""member-row"">
  <div class=""avatar-wrap on-paper"">
    <div class=""avatar"" style=""width:32px;height:32px;background:{m.User?.GetAvatarColor()};font-size:.75rem;"">{m.User?.GetInitials()}</div>
    <span class=""presence {(m.User?.IsOnline == true ? "online" : "offline")}""></span>
  </div>
  <div class=""flex-grow-1"" style=""min-width:0;"">
    <div style=""font-size:.83rem;font-weight:600;"">{System.Web.HttpUtility.HtmlEncode(m.User?.DisplayName ?? "")}{(m.UserId == CurrentUser.UserId ? " <span style='color:var(--ash-400);font-size:.72rem;'>(You)</span>" : "")}</div>
    <div style=""font-size:.65rem;color:var(--ash-400);"">{(ch.OwnerUserId == m.UserId ? "Owner" : "Member")}</div>
  </div>
  {transferBtn}
  {removeBtn}
</div>";
            }));

            // Build invite section: search box that lets owner/member add someone
            string inviteSection = $@"
<div class=""info-section"">
  <span class=""info-section-title"">Invite people</span>
  <div class=""input-wrap mt-2 mb-2"">
    <input id=""channelInviteSearch"" class=""field-input"" placeholder=""Search users to add…""
           style=""font-size:.82rem;"" oninput=""filterInviteList(this.value)"" />
  </div>
  <div id=""inviteUserList"" style=""max-height:160px;overflow-y:auto;"" class=""thin-scroll""></div>
  <div id=""inviteUserListEmpty"" style=""font-size:.8rem;color:var(--ash-400);display:none;padding:.4rem 0;"">No users found.</div>
</div>
<script>
(function(){{
  var allUsers = {BuildAllUsersJson(ch)};
  function filterInviteList(q){{
    q = (q||'').toLowerCase();
    var filtered = allUsers.filter(function(u){{return u.name.toLowerCase().indexOf(q)!==-1||u.username.toLowerCase().indexOf(q)!==-1;}});
    var list = document.getElementById('inviteUserList');
    var empty = document.getElementById('inviteUserListEmpty');
    if(!filtered.length){{ list.innerHTML=''; empty.style.display=''; return; }}
    empty.style.display='none';
    list.innerHTML = filtered.map(function(u){{
      return '<button type=""button"" class=""rail-item w-100 mb-1"" onclick=""inviteToChannel('+u.id+')"" style=""color:var(--ash-800);"">' +
        '<div class=""avatar"" style=""width:28px;height:28px;background:'+u.color+';font-size:.65rem;flex-shrink:0;"">'+u.initials+'</div>' +
        '<div style=""text-align:left;min-width:0;""><div style=""font-size:.8rem;font-weight:600;"">'+escHtml(u.name)+'</div>' +
        '<div style=""font-size:.72rem;color:var(--ash-500);"">@'+escHtml(u.username)+'</div></div></button>';
    }}).join('');
  }}
  window.filterInviteList = filterInviteList;
  filterInviteList('');
}})();
</script>";

            string pinnedSection = BuildPinnedSection();
            string sharedFiles   = BuildSharedFilesSection();

            return $@"
<div class=""info-panel-head"">
  <strong class=""font-display"" style=""font-size:.9rem;"">Channel Info</strong>
  <button type=""button"" class=""icon-btn"" onclick=""toggleInfoPanel()"" aria-label=""Close channel info panel"">
    <svg width=""16"" height=""16"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.2""><path d=""M18 6 6 18M6 6l12 12""/></svg>
  </button>
</div>
<div class=""info-hero"">
  <div style=""font-size:2.5rem;margin-bottom:.5rem;"">{ch.Icon}</div>
  <h6 class=""font-display fw-bold mb-0"">#{System.Web.HttpUtility.HtmlEncode(ch.Name)}</h6>
  <p style=""font-size:.82rem;color:var(--ash-500);margin:.15rem 0 .5rem;"">{System.Web.HttpUtility.HtmlEncode(ch.Topic ?? "")}</p>
  <span class=""badge-soft"">{ch.Members.Count} members</span>
</div>
<div class=""info-section"">
  <div class=""d-flex justify-content-between align-items-center mb-2"">
    <span class=""info-section-title"">Members — {ch.Members.Count}</span>
  </div>
  {memberRows}
</div>
{inviteSection}
{pinnedSection}
{sharedFiles}";
        }

        /// <summary>Serialises users not already in the channel to a JSON array for the invite search.</summary>
        private string BuildAllUsersJson(Channel ch)
        {
            var memberIds = new System.Collections.Generic.HashSet<int>(ch.Members.Select(m => m.UserId));
            var candidates = _users.GetAll()
                .Where(u => !memberIds.Contains(u.UserId) && !u.IsSuspended && u.UserId != CurrentUser.UserId)
                .Take(100)
                .ToList();

            var entries = candidates.Select(u =>
                $"{{\"id\":{u.UserId},\"name\":\"{System.Web.HttpUtility.JavaScriptStringEncode(u.DisplayName)}\"," +
                $"\"username\":\"{System.Web.HttpUtility.JavaScriptStringEncode(u.Username)}\"," +
                $"\"initials\":\"{System.Web.HttpUtility.JavaScriptStringEncode(u.GetInitials())}\"," +
                $"\"color\":\"{u.GetAvatarColor()}\"}}");

            return "[" + string.Join(",", entries) + "]";
        }

        /// <summary>Builds the pinned messages section for the info panel.</summary>
        private string BuildPinnedSection()
        {
            List<PinnedMessage> pins;
            if (IsChannel && SelectedChannelId > 0)
                pins = _pinnedMsgs.GetByChannel(SelectedChannelId);
            else if (!IsChannel && SelectedConversationId > 0)
                pins = _pinnedMsgs.GetByConversation(SelectedConversationId);
            else
                return "";

            if (!pins.Any())
                return @"
<div class=""info-section"">
  <span class=""info-section-title"">Pinned messages</span>
  <p style=""font-size:.8rem;color:var(--ash-400);text-align:center;padding:.5rem 0;"">No pinned messages yet.</p>
</div>";

            var rows = string.Join("", pins.Select(p =>
            {
                string body = p.Message?.GetDisplayBody() ?? "";
                if (body.Length > 80) body = body.Substring(0, 77) + "…";
                return $@"
<div class=""pinned-row"">
  <div class=""d-flex align-items-start gap-2"">
    <svg width=""13"" height=""13"" viewBox=""0 0 24 24"" fill=""none"" stroke=""var(--signal-500)"" stroke-width=""2"" style=""flex-shrink:0;margin-top:2px;""><path d=""M12 17v5""/><path d=""M9 10.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24V16a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V7h1a2 2 0 0 0 0-4H8a2 2 0 0 0 0 4h1z""/></svg>
    <div style=""min-width:0;"">
      <div style=""font-size:.78rem;font-weight:600;"">{System.Web.HttpUtility.HtmlEncode(p.Message?.Sender?.DisplayName ?? "")}</div>
      <div style=""font-size:.76rem;color:var(--ash-500);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;"">{System.Web.HttpUtility.HtmlEncode(body)}</div>
    </div>
    <button type=""button"" class=""icon-btn"" style=""width:22px;height:22px;margin-left:auto;flex-shrink:0;"" onclick=""unpinMessage({p.PinnedMessageId},{p.MessageId})"" title=""Unpin"">
      <svg width=""11"" height=""11"" viewBox=""0 0 24 24"" fill=""none"" stroke=""currentColor"" stroke-width=""2.5""><path d=""M18 6 6 18M6 6l12 12""/></svg>
    </button>
  </div>
</div>";
            }));

            return $@"
<div class=""info-section"">
  <span class=""info-section-title"">Pinned messages — {pins.Count}</span>
  {rows}
</div>";
        }

        private string BuildSharedFilesSection()
        {
            // Query attachments from messages in this conversation / channel
            List<Attachment> attachments;
            using (var db = new Data.RelayChatDbContext())
            {
                if (IsChannel && SelectedChannelId > 0)
                {
                    attachments = db.Attachments
                        .Where(a => a.Message.ChannelId == SelectedChannelId && !a.Message.IsDeleted)
                        .OrderByDescending(a => a.UploadedAt)
                        .Take(8)
                        .ToList();
                }
                else if (!IsChannel && SelectedConversationId > 0)
                {
                    attachments = db.Attachments
                        .Where(a => a.Message.ConversationId == SelectedConversationId && !a.Message.IsDeleted)
                        .OrderByDescending(a => a.UploadedAt)
                        .Take(8)
                        .ToList();
                }
                else
                {
                    attachments = new List<Attachment>();
                }
            }

            if (!attachments.Any())
            {
                return @"
<div class=""info-section"">
  <span class=""info-section-title"">Shared files</span>
  <p style=""font-size:.8rem;color:var(--ash-400);text-align:center;padding:.5rem 0;"">No files shared yet.</p>
</div>";
            }

            var rows = string.Join("", attachments.Select(a =>
            {
                string url   = ResolveUrl($"~/FileServeHandler.ashx?f={Uri.EscapeDataString(a.StoragePath)}");
                string ext   = (a.FileExtension ?? "").TrimStart('.').ToUpperInvariant();
                string name  = a.FileName ?? a.StoragePath;
                if (name.Length > 32) name = name.Substring(0, 29) + "…";
                return $@"
<a href=""{url}"" target=""_blank"" class=""d-flex align-items-center gap-2 py-2"" style=""text-decoration:none;border-bottom:1px solid var(--line-soft);"">
  <div style=""width:32px;height:32px;border-radius:8px;background:var(--signal-100);display:flex;align-items:center;justify-content:center;font-family:var(--font-mono);font-size:.6rem;font-weight:700;color:var(--signal-600);flex-shrink:0;"">{ext}</div>
  <div style=""min-width:0;"">
    <div style=""font-size:.78rem;font-weight:600;color:var(--ash-800);overflow:hidden;text-overflow:ellipsis;white-space:nowrap;"">{System.Web.HttpUtility.HtmlEncode(name)}</div>
    <div style=""font-size:.68rem;color:var(--ash-400);"">{FormatFileSize(a.FileSize)}</div>
  </div>
</a>";
            }));

            return $@"
<div class=""info-section"">
  <span class=""info-section-title"">Shared files — {attachments.Count}</span>
  {rows}
</div>";
        }

        /* ── Thread panel ────────────────────────────────────────────── */
        protected void btnLoadThread_Click(object sender, EventArgs e)
        {
            RestoreConvoState();
            string arg = Request.Form["__EVENTARGUMENT"] ?? "";
            if (!int.TryParse(arg, out int msgId))
            {
                string hdnMsgId = Request.Form["hdnThreadMsgId"] ?? "";
                int.TryParse(hdnMsgId, out msgId);
            }
            if (msgId <= 0) return;

            ThreadParentMessageId = msgId;
            var parent = _messages.GetById(msgId);
            if (parent == null) return;

            // Build parent bubble HTML
            string parentHtml = $@"
<div class=""d-flex gap-2"">
  <div class=""avatar"" style=""width:28px;height:28px;background:{parent.Sender?.GetAvatarColor()};font-size:.62rem;flex-shrink:0;"">{parent.Sender?.GetInitials()}</div>
  <div style=""min-width:0;"">
    <div style=""font-size:.78rem;font-weight:700;"">{System.Web.HttpUtility.HtmlEncode(parent.Sender?.DisplayName ?? "")}
      <span class=""font-mono"" style=""font-weight:400;color:var(--ash-400);font-size:.68rem;"">{parent.GetFormattedTime()}</span>
    </div>
    <div style=""font-size:.82rem;margin-top:.15rem;"">{System.Web.HttpUtility.HtmlEncode(parent.GetDisplayBody())}</div>
  </div>
</div>";

            // Replies: messages that share the same parent (stored via ParentMessageId if the schema supports it)
            // Fall back to showing only the parent for now if no reply FK exists yet
            var replies = _messages.GetReplies(msgId);
            string repliesHtml = string.Join("", replies.Select(r =>
            {
                bool own = r.SenderUserId == CurrentUser.UserId;
                return $@"
<div class=""msg-row {(own ? "own" : "")}"">
  {(own ? "" : $"<div class=\"avatar\" style=\"width:28px;height:28px;background:{r.Sender?.GetAvatarColor()};font-size:.62rem;flex-shrink:0;\">{r.Sender?.GetInitials()}</div>")}
  <div class=""msg-col"">
    {(own ? "" : $"<div class=\"msg-sender\">{System.Web.HttpUtility.HtmlEncode(r.Sender?.DisplayName ?? "")}</div>")}
    <div class=""bubble"">{System.Web.HttpUtility.HtmlEncode(r.GetDisplayBody())}</div>
    <div class=""msg-foot""><span class=""t"">{r.GetFormattedTime()}</span></div>
  </div>
</div>";
            }));

            // Inject via startup script (the offcanvas body is outside UpdatePanels)
            string parentJs  = System.Web.HttpUtility.JavaScriptStringEncode(parentHtml);
            string repliesJs = System.Web.HttpUtility.JavaScriptStringEncode(repliesHtml);
            string countJs   = replies.Count + " " + (replies.Count == 1 ? "reply" : "replies");

            ClientScript.RegisterStartupScript(GetType(), "openThread", $@"
(function() {{
  document.getElementById('threadParent').innerHTML   = '{parentJs}';
  document.getElementById('threadReplies').innerHTML  = '{repliesJs}';
  document.getElementById('threadReplyCount').textContent = '{countJs}';
  var oc = new bootstrap.Offcanvas(document.getElementById('threadOffcanvas'));
  oc.show();
}})();", true);
        }

        protected void btnThreadSend_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            RestoreConvoState();
            string body = txtThreadReply.Text.Trim();
            if (string.IsNullOrEmpty(body) || ThreadParentMessageId <= 0) return;

            // Send as a reply to the parent message
            int? convoId    = IsChannel ? (int?)null : SelectedConversationId;
            int? channelId  = IsChannel ? (int?)SelectedChannelId : (int?)null;

            _messages.Add(new Message
            {
                ConversationId    = convoId > 0 ? convoId : null,
                ChannelId         = channelId > 0 ? channelId : null,
                SenderUserId      = CurrentUser.UserId,
                Body              = body,
                SentAt            = DateTime.UtcNow,
                ParentMessageId   = ThreadParentMessageId
            });

            txtThreadReply.Text = "";
            // Reload thread view via another btnLoadThread postback simulation
            btnLoadThread_Click(sender, e);
        }

        /* ── Timer tick (auto-refresh messages) ─────────────────────── */
        protected void tmrRefresh_Tick(object sender, EventArgs e)
        {
            RestoreConvoState();
            if (SelectedConversationId > 0 || SelectedChannelId > 0)
            {
                BindMessages();
                upMessages.Update();
            }

            BindRail();
            BindNotifications();
            upRail.Update();
            upNotifs.Update();
        }

        /* ── Send message ────────────────────────────────────────────── */
        protected void btnSend_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;
            RestoreConvoState();

            string body = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(body)) return;

            Message msg;
            if (IsChannel && SelectedChannelId > 0)
            {
                msg = new Message
                {
                    ChannelId    = SelectedChannelId,
                    SenderUserId = CurrentUser.UserId,
                    Body         = body,
                    SentAt       = DateTime.UtcNow
                };
                _messages.Add(msg);
                // Parse and persist @mention rows
                ParseAndSaveMentions(msg, body, isChannel: true);
            }
            else if (!IsChannel && SelectedConversationId > 0)
            {
                msg = new Message
                {
                    ConversationId = SelectedConversationId,
                    SenderUserId   = CurrentUser.UserId,
                    Body           = body,
                    SentAt         = DateTime.UtcNow
                };
                _messages.Add(msg);
                ParseAndSaveMentions(msg, body, isChannel: false);
            }

            txtMessage.Text = "";
            BindMessages();
            BindRail();
            upMessages.Update();
            upRail.Update();
        }

        /// <summary>
        /// Scans the message body for @username tokens and writes a Mention row
        /// for each user found that is a member of the channel (or the other DM participant).
        /// </summary>
        private void ParseAndSaveMentions(Message msg, string body, bool isChannel)
        {
            var words = body.Split(new[] { ' ', '\n', '\r', '\t', ',', '.', '!', '?' },
                System.StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words)
            {
                if (!word.StartsWith("@") || word.Length < 2) continue;
                string username = word.Substring(1).TrimEnd(':', ';');
                var mentioned = _users.GetByUsernameOrEmail(username);
                if (mentioned == null || mentioned.UserId == CurrentUser.UserId) continue;

                // Guard: for channels, the mentioned user must be a member
                if (isChannel && !_channels.IsMember(msg.ChannelId.Value, mentioned.UserId)) continue;

                // Reload the message to get its DB-assigned ID (Add() doesn't update the POCO id)
                // We use username uniqueness so we don't double-insert for repeated @mentions
                var existingCheck = _mentions.GetByMessage(msg.MessageId);
                if (existingCheck.Any(m => m.MentionedUserId == mentioned.UserId)) continue;

                _mentions.Add(new Mention
                {
                    MessageId       = msg.MessageId,
                    MentionedUserId = mentioned.UserId,
                    IsRead          = false,
                    CreatedAt       = DateTime.UtcNow
                });
            }
        }

        /* ── Rail repeater item commands ─────────────────────────────── */
        protected void rptDMs_ItemCommand(object source, System.Web.UI.WebControls.RepeaterCommandEventArgs e) { }
        protected void rptChannels_ItemCommand(object source, System.Web.UI.WebControls.RepeaterCommandEventArgs e) { }

        /* ── User search (new DM modal) ──────────────────────────────── */
        protected void txtUserSearch_TextChanged(object sender, EventArgs e)
        {
            BindUserSearch(txtUserSearch.Text);
            upUserSearch.Update();
        }

        private void BindUserSearch(string query)
        {
            var results = _users.Search(query)
                .Where(u => u.UserId != CurrentUser.UserId && !u.IsSuspended)
                .Take(20)
                .ToList();
            rptUserSearch.DataSource = results;
            rptUserSearch.DataBind();
        }

        protected void rptUserSearch_ItemCommand(object source, System.Web.UI.WebControls.RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "StartDM") return;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out int otherId) ||
                otherId <= 0 || otherId == CurrentUser.UserId)
                return;

            var otherUser = _users.GetById(otherId);
            if (otherUser == null || otherUser.IsSuspended) return;

            var convo   = _convos.GetOrCreate(CurrentUser.UserId, otherId);
            SelectedConversationId = convo.ConversationId;
            IsChannel = false;
            ViewState["SelectedConversationId"] = convo.ConversationId;
            ViewState["IsChannel"] = false;
            MarkConversationRead();
            BindMessages();
            BindRail();
            BindNotifications();
            BindInfoPanel();
            UpdateConvoHeader();
            tmrRefresh.Enabled = true;
            upMessages.Update();
            upRail.Update();
            upInfoPanel.Update();
            upNotifs.Update();
            RegisterConversationActivation("dm", convo.ConversationId, "activateNewDm");
        }

        protected string BuildUserSearchItem(string displayName, string username, string initials, string color, bool isOnline)
        {
            return $@"<div class=""d-flex align-items-center gap-2 w-100"">
  <div class=""avatar"" style=""width:34px;height:34px;background:{color};font-size:.78rem;flex-shrink:0;"">{System.Web.HttpUtility.HtmlEncode(initials)}</div>
  <div style=""text-align:left;min-width:0;"">
    <div style=""font-size:.85rem;font-weight:600;color:var(--ash-800);"">{System.Web.HttpUtility.HtmlEncode(displayName)}</div>
    <div style=""font-size:.75rem;color:var(--ash-500);"">@{System.Web.HttpUtility.HtmlEncode(username)} · {(isOnline ? "Online" : "Offline")}</div>
  </div>
</div>";
        }

        private void RegisterConversationActivation(string type, int id, string key)
        {
            string script = $"window.pendingConvoActivation = {{ type: '{type}', id: {id} }};" +
                "if (typeof activateConvoUI === 'function') {" +
                "activateConvoUI(window.pendingConvoActivation.type, window.pendingConvoActivation.id);" +
                "closeNewConvoModal(); window.pendingConvoActivation = null;}";
            ScriptManager.RegisterStartupScript(upMessages, GetType(), key, script, true);
        }

        /* ── Create channel ──────────────────────────────────────────── */
        protected void btnCreateChannel_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            string name  = txtNewChannelName.Text.Trim().ToLower().Replace(" ", "-");
            string topic = txtNewChannelTopic.Text.Trim();

            var ch = new Channel
            {
                Name        = name,
                Topic       = topic,
                Icon        = "💬",
                OwnerUserId = CurrentUser.UserId,
                CreatedAt   = DateTime.UtcNow
            };
            _channels.Add(ch);
            _channels.AddMember(ch.ChannelId, CurrentUser.UserId);
            SelectedChannelId = ch.ChannelId;
            IsChannel = true;
            ViewState["SelectedChannelId"] = ch.ChannelId;
            ViewState["IsChannel"] = true;

            txtNewChannelName.Text  = "";
            txtNewChannelTopic.Text = "";

            BindMessages();
            BindRail();
            BindInfoPanel();
            UpdateConvoHeader();
            tmrRefresh.Enabled = true;
            upMessages.Update();
            upRail.Update();
            upInfoPanel.Update();
            RegisterConversationActivation("channel", ch.ChannelId, "activateNewChannel");
        }

        /* ── Save profile settings ───────────────────────────────────── */
        protected void btnSaveProfile_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid) return;

            CurrentUser.DisplayName   = txtSetDisplayName.Text.Trim();
            CurrentUser.StatusMessage = txtSetStatus.Text.Trim();
            _users.Update(CurrentUser);

            litFooterName.Text = System.Web.HttpUtility.HtmlEncode(CurrentUser.DisplayName);
            pnlSettingsSaved.Visible = true;
            upSettings.Update();
        }

        /* ── Save notification / privacy settings ────────────────────── */
        protected void btnSaveUserSettings_Click(object sender, EventArgs e)
        {
            using (var db = new Data.RelayChatDbContext())
            {
                var settings = db.UserSettings.FirstOrDefault(s => s.UserId == CurrentUser.UserId);
                if (settings == null)
                {
                    settings = new UserSetting { UserId = CurrentUser.UserId };
                    db.UserSettings.Add(settings);
                }

                // ── Notifications ────────────────────────────────────────
                if (bool.TryParse(Request.Form["hdnSettingToasts"],    out bool toasts))    settings.ToastNotifications = toasts;
                if (bool.TryParse(Request.Form["hdnSettingSound"],     out bool sound))     settings.SoundAlerts        = sound;
                if (bool.TryParse(Request.Form["hdnSettingMentions"],  out bool mentions))  settings.MentionsOnly       = mentions;

                // ── Appearance ───────────────────────────────────────────
                string fs = Request.Form["hdnSettingFontSize"] ?? "";
                if (fs == "0.85" || fs == "1" || fs == "1.18")   settings.FontSize   = fs;
                if (bool.TryParse(Request.Form["hdnSettingCompact"],   out bool compact))   settings.CompactMode        = compact;

                // ── Privacy ──────────────────────────────────────────────
                if (bool.TryParse(Request.Form["hdnSettingReadReceipts"],   out bool readReceipts))   settings.ShowReadReceipts                 = readReceipts;
                if (bool.TryParse(Request.Form["hdnSettingOnlineStatus"],   out bool onlineStatus))   settings.ShowOnlineStatus                 = onlineStatus;
                if (bool.TryParse(Request.Form["hdnSettingPreviews"],       out bool previews))       settings.MessagePreviewsInNotifications   = previews;

                // ── Legacy fields still stored ───────────────────────────
                if (bool.TryParse(Request.Form["hdnSettingEmailNotif"],       out bool emailNotif))       settings.EmailNotifications  = emailNotif;
                if (bool.TryParse(Request.Form["hdnSettingTypingIndicator"],  out bool typingIndicator))  settings.ShowTypingIndicator = typingIndicator;

                settings.UpdatedAt = DateTime.UtcNow;
                db.SaveChanges();

                // Push updated values back to the hidden field so the JS
                // seed block re-applies them without a full page reload.
                hfUserSettings.Value = SerializeSettings(settings);
            }

            // Flash the "Saved" badge in the settings modal
            ScriptManager.RegisterStartupScript(this, GetType(), "settingsSaved",
                @"(function(){
                    var b=document.getElementById('settingsSavedBadge');
                    if(!b)return;
                    b.style.display='block';
                    clearTimeout(b._t);
                    b._t=setTimeout(function(){b.style.display='none';},1800);
                })();", true);
        }

        protected void btnUpdatePresence_Click(object sender, EventArgs e)
        {
            if (!bool.TryParse(Request.Form["__EVENTARGUMENT"], out bool showOnlineStatus)) return;

            using (var db = new Data.RelayChatDbContext())
            {
                var settings = db.UserSettings.FirstOrDefault(s => s.UserId == CurrentUser.UserId);
                if (settings == null)
                {
                    settings = new UserSetting { UserId = CurrentUser.UserId };
                    db.UserSettings.Add(settings);
                }

                settings.ShowOnlineStatus = showOnlineStatus;
                settings.UpdatedAt = DateTime.UtcNow;
                db.SaveChanges();
            }

            upSettings.Update();
        }

        /* ── Logout ──────────────────────────────────────────────────── */
        protected void btnLogout_Click(object sender, EventArgs e)
        {
            new UserPresenceRepository().SetSessionStatus(
                CurrentUser.UserId, Session.SessionID, Request.UserHostAddress, false);
            Session.Abandon();
            FormsAuthentication.SignOut();
            Response.Redirect("~/Login.aspx", true);
        }
    }
}
