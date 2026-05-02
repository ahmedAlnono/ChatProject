// Services/Interfaces/ICacheService.cs
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface ICacheService
    {
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);
        Task<T?> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
        Task RemoveAsync(string key);
        Task<bool> ExistsAsync(string key);
        Task RefreshAsync(string key);
        
        // User session caching
        Task CacheUserSessionAsync(int userId, UserSessionDto session);
        Task<UserSessionDto?> GetUserSessionAsync(int userId);
        Task RemoveUserSessionAsync(int userId);
        
        // Message caching
        Task CacheRecentMessagesAsync(int chatId, List<MessageDto> messages);
        Task<List<MessageDto>> GetRecentMessagesAsync(int chatId, int count = 50);
        
        // Typing indicators
        Task SetUserTypingAsync(int chatId, int userId, bool isTyping);
        Task<List<int>> GetUsersTypingAsync(int chatId);
    }
}
