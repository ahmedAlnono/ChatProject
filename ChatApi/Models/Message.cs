// Models/Message.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class Message
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ChatId { get; set; }

        [Required]
        public int SenderId { get; set; }

        [Required]
        [MaxLength(5000)]
        public required string Content { get; set; }

        public MessageType Type { get; set; }

        public MessageStatus Status { get; set; }

        public DateTime SentAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DateTime? ReadAt { get; set; }

        public bool IsEdited { get; set; }

        public DateTime? EditedAt { get; set; }
        public bool IsPinned { get; set; }
        public DateTime? PinnedAt { get; set; }
        public string? MediaUrl { get; set; }
        public string? MediaFileName { get; set; }
        public long? MediaSize { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedAt { get; set; }

        // For reply functionality
        public int? ReplyToMessageId { get; set; }

        // Navigation properties
        public virtual Chat? Chat { get; set; }
        public virtual User? Sender { get; set; }
        public virtual Message? ReplyToMessage { get; set; }
        public virtual IEnumerable<MessageReaction>? MessageReactions {get;set;}
    }
}
