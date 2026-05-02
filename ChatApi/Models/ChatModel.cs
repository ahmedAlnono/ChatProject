// Models/Chat.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class Chat
    {
        [Key]
        public int Id { get; set; }
        
        public DateTime CreatedAt { get; set; }
        
        public DateTime? LastMessageAt { get; set; }
        
        // Navigation properties
        public virtual ICollection<ChatParticipant> Participants { get; set; } = new List<ChatParticipant>();
        public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}
