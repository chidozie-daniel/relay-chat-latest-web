using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RelayChat.Web.Models
{
    [Table("HiddenConversations")]
    public class HiddenConversation
    {
        [Key]
        public int HiddenConversationId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ConversationId { get; set; }

        public DateTime HiddenAt { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }

        [ForeignKey("ConversationId")]
        public virtual Conversation Conversation { get; set; }
    }
}
