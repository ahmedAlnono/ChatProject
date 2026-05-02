// Models/DTOs/UserDto.cs
namespace ChatApi.Models.DTOs
{
    public class UserDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeen { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class UpdateProfileDto
    {
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
    }

    public class UserPresenceDto
    {
        public int UserId { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastSeen { get; set; }
        public string? CurrentActivity { get; set; }
    }

    public class UserStatisticsDto
    {
        public int UserId { get; set; }
        public int TotalMessages { get; set; }
        public int TotalChats { get; set; }
        public int TotalGroups { get; set; }
        public DateTime MemberSince { get; set; }
        public double AverageResponseTime { get; set; }
        public int MostActiveHour { get; set; }
    }
}
