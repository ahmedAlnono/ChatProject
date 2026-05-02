// Models/GroupChatMember.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class GroupChatMember
    {
        [Key]
        public int Id { get; set; }
        
        public int GroupChatId { get; set; }
        public int UserId { get; set; }
        
        public GroupMemberRole Role { get; set; }
        
        public DateTime JoinedAt { get; set; }
        
        public DateTime? LastReadAt { get; set; }
        
        public bool IsMuted { get; set; }
        
        public DateTime? MutedUntil { get; set; }
        
        // Navigation properties
        public virtual GroupChat? GroupChat { get; set; }
        public virtual User? User { get; set; }
    }
}
