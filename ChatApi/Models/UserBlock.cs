// Models/UserBlock.cs
namespace ChatApi.Models
{
    public class UserBlock
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int BlockedUserId { get; set; }
        public DateTime BlockedAt { get; set; }
        
        // Navigation properties
        public virtual User? User { get; set; }
        public virtual User? BlockedUser { get; set; }
    }
}
