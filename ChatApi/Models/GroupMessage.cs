// Models/GroupMessage.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class GroupMessage
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int GroupChatId { get; set; }
        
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
        
        public bool IsDeleted { get; set; }
        
        public DateTime? DeletedAt { get; set; }
        
        public int? ReplyToMessageId { get; set; }
        
        // For mentioning users
        public string? MentionedUserIds { get; set; } // JSON string of user IDs
        
        // Navigation properties
        public virtual GroupChat? GroupChat { get; set; }
        public virtual User? Sender { get; set; }
        public virtual GroupMessage? ReplyToMessage { get; set; }
    }
}
