// Services/Implementations/CacheService.cs
using System.Collections.Concurrent;
using System.Text.Json;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace ChatApi.Services.Implementations
{
    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<CacheService> _logger;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks;
        private readonly Dictionary<string, Timer> _expirationTimers;

        public CacheService(IMemoryCache memoryCache, ILogger<CacheService> logger)
        {
            _memoryCache = memoryCache;
            _logger = logger;
            _locks = new ConcurrentDictionary<string, SemaphoreSlim>();
            _expirationTimers = [];
        }

        public async Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
        {
            if (_memoryCache.TryGetValue(key, out T? cachedValue) && cachedValue != null)
            {
                return cachedValue;
            }

            var lockObj = _locks.GetOrAdd(key, new SemaphoreSlim(1, 1));
            await lockObj.WaitAsync();

            try
            {
                if (_memoryCache.TryGetValue(key, out cachedValue) && cachedValue != null)
                {
                    return cachedValue;
                }

                var value = await factory();
                await SetAsync(key, value, expiration);
                return value;
            }
            finally
            {
                lockObj.Release();
                _locks.TryRemove(key, out _);
            }
        }

        public Task<T?> GetAsync<T>(string key)
        {
            _memoryCache.TryGetValue(key, out T? value);
            return Task.FromResult(value);
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            var options = new MemoryCacheEntryOptions();
            
            if (expiration.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiration;
            }
            else
            {
                options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            }

            options.RegisterPostEvictionCallback((k, v, reason, state) =>
            {
                _logger.LogDebug("Cache entry {Key} evicted. Reason: {Reason}", k, reason);
            });

            _memoryCache.Set(key, value, options);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            _memoryCache.Remove(key);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(string key)
        {
            return Task.FromResult(_memoryCache.TryGetValue(key, out _));
        }

        public Task RefreshAsync(string key)
        {
            if (_memoryCache.TryGetValue(key, out object? value))
            {
                _memoryCache.Remove(key);
                _memoryCache.Set(key, value);
            }
            return Task.CompletedTask;
        }

        public async Task CacheUserSessionAsync(int userId, UserSessionDto session)
        {
            var key = $"user_session_{userId}";
            await SetAsync(key, session, TimeSpan.FromHours(1));
        }

        public async Task<UserSessionDto?> GetUserSessionAsync(int userId)
        {
            var key = $"user_session_{userId}";
            return await GetAsync<UserSessionDto>(key);
        }

        public async Task RemoveUserSessionAsync(int userId)
        {
            var key = $"user_session_{userId}";
            await RemoveAsync(key);
        }

        public async Task CacheRecentMessagesAsync(int chatId, List<MessageDto> messages)
        {
            var key = $"recent_messages_{chatId}";
            await SetAsync(key, messages.Take(50).ToList(), TimeSpan.FromMinutes(10));
        }

        public async Task<List<MessageDto>> GetRecentMessagesAsync(int chatId, int count = 50)
        {
            var key = $"recent_messages_{chatId}";
            var messages = await GetAsync<List<MessageDto>>(key);
            return messages?.Take(count).ToList() ?? [];
        }

        public async Task SetUserTypingAsync(int chatId, int userId, bool isTyping)
        {
            var key = $"typing_{chatId}";
            var typingUsers = await GetAsync<List<int>>(key) ?? [];
            
            if (isTyping && !typingUsers.Contains(userId))
            {
                typingUsers.Add(userId);
                await SetAsync(key, typingUsers, TimeSpan.FromSeconds(5));
                
                // Auto-remove after 5 seconds
                var timer = new Timer(async _ =>
                {
                    var current = await GetAsync<List<int>>(key) ?? [];
                    if (current.Contains(userId))
                    {
                        current.Remove(userId);
                        await SetAsync(key, current, TimeSpan.FromSeconds(5));
                    }
                }, null, 5000, Timeout.Infinite);
            }
            else if (!isTyping && typingUsers.Contains(userId))
            {
                typingUsers.Remove(userId);
                await SetAsync(key, typingUsers, TimeSpan.FromSeconds(5));
            }
        }

        public async Task<List<int>> GetUsersTypingAsync(int chatId)
        {
            var key = $"typing_{chatId}";
            return await GetAsync<List<int>>(key) ?? [];
        }

        // Additional cache methods for specific use cases
        public async Task CacheUserPresenceAsync(int userId, UserPresenceDto presence)
        {
            var key = $"user_presence_{userId}";
            await SetAsync(key, presence, TimeSpan.FromSeconds(30));
        }

        public async Task<UserPresenceDto?> GetUserPresenceAsync(int userId)
        {
            var key = $"user_presence_{userId}";
            return await GetAsync<UserPresenceDto>(key);
        }

        public async Task InvalidateUserCache(int userId)
        {
            var patterns = new[] { $"user_*{userId}*", $"user_session_{userId}", $"user_presence_{userId}" };
            foreach (var pattern in patterns)
            {
                // Note: In a real implementation with Redis, you'd use pattern matching
                await RemoveAsync(pattern);
            }
        }

        public async Task<Dictionary<string, object>> GetCacheStats()
        {
            var stats = new Dictionary<string, object>
            {
                { "TotalLocks", _locks.Count },
                { "MemoryCacheSize", "N/A" },
                { "ActiveTimers", _expirationTimers.Count }
            };
            return await Task.FromResult(stats);
        }
    }
}
