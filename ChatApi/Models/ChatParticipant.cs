// Models/ChatParticipant.cs
using System.ComponentModel.DataAnnotations;

namespace ChatApi.Models
{
    public class ChatParticipant
    {
        [Key]
        public int Id { get; set; }
        
        public int ChatId { get; set; }
        public int UserId { get; set; }
        
        public DateTime JoinedAt { get; set; }
        
        public DateTime? LastReadAt { get; set; }
        
        // Navigation properties
        public virtual Chat? Chat { get; set; }
        public virtual User? User { get; set; }
    }
}
