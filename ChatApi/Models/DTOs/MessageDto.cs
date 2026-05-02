namespace ChatApi.Models.DTOs
{
    public class SendMessageDto
    {
        public int ChatId { get; set; }
        public int SenderId { get; set; }
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; } = MessageType.Text;
        public int? ReplyToMessageId { get; set; }
    }

    public class MessageDto
    {
        public int Id { get; set; }
        public int ChatId { get; set; }
        public int SenderId { get; set; }
        public UserDto? Sender { get; set; }
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; }
        public MessageStatus Status { get; set; }
        public DateTime SentAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public string? MediaUrl { get; set; }
        public string? MediaFileName { get; set; }
        public long? MediaSize { get; set; }
        public bool IsEdited { get; set; }
        public DateTime? EditedAt { get; set; }
        public List<MessageReactionDto> Reactions { get; set; } = [];
        public int? ReplyToMessageId { get; set; }
        public MessageDto? ReplyToMessage { get; set; }
    }

    public class MessageReactionDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Reaction { get; set; } = string.Empty;
        public DateTime ReactedAt { get; set; }
    }

    public class MessageReadStatusDto
    {
        public int MessageId { get; set; }
        public int TotalDelivered { get; set; }
        public int TotalRead { get; set; }
        public List<UserDto> ReadBy { get; set; } = [];
        public List<UserDto> DeliveredTo { get; set; } = [];
    }

    public class ForwardMessageDto
    {
        public int OriginalMessageId { get; set; }
        public List<int> TargetChatIds { get; set; } = [];
        public int ForwardedByUserId { get; set; }
    }

    public class ReplyMessageDto
    {
        public int OriginalMessageId { get; set; }
        public int ChatId { get; set; }
        public int SenderId { get; set; }
        public string Content { get; set; } = string.Empty;
    }

    public class SendMediaMessageDto
    {
        public int ChatId { get; set; }
        public int SenderId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public MessageType MediaType { get; set; }
        public string? Caption { get; set; }
    }

    public class MessageStatisticsDto
    {
        public int TotalMessagesSent { get; set; }
        public int TotalMediaMessages { get; set; }
        public Dictionary<DateTime, int> MessagesPerDay { get; set; } = [];
        public Dictionary<int, int> TopChats { get; set; } = [];
        public double AverageMessageLength { get; set; }
        public Dictionary<string, int> ReactionUsage { get; set; } = [];
    }
}
