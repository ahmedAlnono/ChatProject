namespace ChatApi.Models
{
    public class MessageReaction
    {
        public int Id { get; set; }
        public int MessageId { get; set; }
        public int UserId { get; set; }
        public string Reaction { get; set; } = string.Empty;
        public DateTime ReactedAt { get; set; }
        
        // Navigation properties
        public virtual Message? Message { get; set; }
        public virtual User? User { get; set; }
    }
}
