using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public required string Email { get; set; }

        [Required]
        [MaxLength(50)]
        public required string Username { get; set; }

        [Required]
        public required string PasswordHash { get; set; }

        [MaxLength(200)]
        public string? AvatarUrl { get; set; }

        public bool IsOnline { get; set; }

        public DateTime? LastSeen { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Auth/session fields
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }
        public string? PasswordResetToken { get; set; }
        public DateTime? PasswordResetTokenExpiry { get; set; }
        public string? EmailVerificationCode { get; set; }
        public bool EmailVerified { get; set; }

        // Navigation properties
        public virtual ICollection<ChatParticipant> ChatParticipants { get; set; } = [];
        public virtual ICollection<Message> SentMessages { get; set; } = [];
        public virtual ICollection<GroupChatMember> GroupChatMembers { get; set; } = [];
        public virtual ICollection<GroupMessage> GroupMessages { get; set; } = [];
    }
}
