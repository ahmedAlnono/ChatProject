namespace ChatApi.Models.DTOs
{
    public class ChatDto
    {
        public int Id { get; set; }
        public List<UserDto> Participants { get; set; } = [];
        public MessageDto? LastMessage { get; set; }
        public int UnreadCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public bool IsMuted { get; set; }
        public bool IsArchived { get; set; }
    }

    public class ChatParticipantsDto
    {
        public int ChatId { get; set; }
        public List<UserDto> Participants { get; set; } = [];
        public int TotalCount { get; set; }
    }

    public class ChatSearchResultDto
    {
        public List<ChatDto> Chats { get; set; } = [];
        public int TotalCount { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public bool HasMore { get; set; }
    }

    public class ChatStatisticsDto
    {
        public int ChatId { get; set; }
        public int TotalMessages { get; set; }
        public int TotalParticipants { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastActiveAt { get; set; }
        public Dictionary<int, int> MessagesPerUser { get; set; } = [];
        public Dictionary<DateTime, int> MessagesPerDay { get; set; } = [];
    }
}
