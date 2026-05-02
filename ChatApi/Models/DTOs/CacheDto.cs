// Models/DTOs/CacheDto.cs
namespace ChatApi.Models.DTOs
{
    public class UserSessionDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public List<string> ActiveConnections { get; set; } = [];
    }
}