// Models/GroupChat.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class GroupChat
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [MaxLength(100)]
        public required string Name { get; set; }
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        [MaxLength(200)]
        public string? AvatarUrl { get; set; }
        
        public int CreatedByUserId { get; set; }
        
        public DateTime CreatedAt { get; set; }
        
        public DateTime? LastMessageAt { get; set; }
        
        public bool IsPrivate { get; set; }
        
        public string? InviteCode { get; set; }
        
        // Navigation properties
        public virtual User? CreatedByUser { get; set; }
        public virtual ICollection<GroupChatMember> Members { get; set; } = new List<GroupChatMember>();
        public virtual ICollection<GroupMessage> Messages { get; set; } = new List<GroupMessage>();
    }
}
