using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RelayChat.Web.Models
{
    [Table("UserSettings")]
    public class UserSetting
    {
        [Key]
        public int UserSettingId { get; set; }

        [Required]
        public int UserId { get; set; }

        [MaxLength(20)]
        public string Theme { get; set; } = "system";

        [MaxLength(10)]
        public string Language { get; set; } = "en-US";

        public bool EmailNotifications { get; set; } = true;
        public bool PushNotifications { get; set; } = true;
        public bool DesktopNotifications { get; set; } = true;
        public bool SoundNotifications { get; set; } = true;

        public bool ShowReadReceipts { get; set; } = true;
        public bool ShowTypingIndicator { get; set; } = true;
        public bool AutoDownloadMedia { get; set; } = true;

        [MaxLength(20)]
        public string MessageDisplay { get; set; } = "comfortable";

        // ── Notification panel ───────────────────────────────────────────
        /// <summary>Show in-app toast popups for new messages.</summary>
        public bool ToastNotifications { get; set; } = true;

        /// <summary>Play a sound for new messages.</summary>
        public bool SoundAlerts { get; set; } = false;

        /// <summary>Only notify for @mentions in channels (not every message).</summary>
        public bool MentionsOnly { get; set; } = false;

        // ── Appearance panel ─────────────────────────────────────────────
        /// <summary>Chat font scale: "0.85", "1", or "1.18".</summary>
        [MaxLength(5)]
        public string FontSize { get; set; } = "1";

        /// <summary>Compact mode — tighter message spacing.</summary>
        public bool CompactMode { get; set; } = false;

        // ── Privacy panel ────────────────────────────────────────────────
        /// <summary>Show online status (presence dot) to others.</summary>
        public bool ShowOnlineStatus { get; set; } = true;

        /// <summary>Include message text in browser (desktop) notifications.</summary>
        public bool MessagePreviewsInNotifications { get; set; } = true;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}