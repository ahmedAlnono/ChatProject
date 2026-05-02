// Services/Implementations/UserService.cs
using ChatApi.Data;
using ChatApi.Models;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApi.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<UserService> _logger;
        private readonly ICacheService _cacheService;
        private readonly IConnectionManager _connectionManager;

        public UserService(
            ApplicationDbContext context,
            ILogger<UserService> logger,
            ICacheService cacheService,
            IConnectionManager connectionManager)
        {
            _context = context;
            _logger = logger;
            _cacheService = cacheService;
            _connectionManager = connectionManager;
        }

        public async Task<UserDto?> GetUserByIdAsync(int userId)
        {
            try
            {
                var cacheKey = $"user_{userId}";
                var cachedUser = await _cacheService.GetAsync<UserDto>(cacheKey);

                if (cachedUser != null)
                    return cachedUser;

                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return null;

                var userDto = MapToUserDto(user);
                await _cacheService.SetAsync(cacheKey, userDto, TimeSpan.FromMinutes(30));

                return userDto;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by ID {UserId}", userId);
                return null;
            }
        }

        public async Task<UserDto?> GetUserByUsernameAsync(string username)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);

                return user != null ? MapToUserDto(user) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by username {Username}", username);
                return null;
            }
        }

        public async Task<UserDto?> GetUserByEmailAsync(string email)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == email);

                return user != null ? MapToUserDto(user) : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user by email {Email}", email);
                return null;
            }
        }

        public async Task<List<UserDto>> GetAllUsersAsync(int page = 1, int pageSize = 50)
        {
            try
            {
                var users = await _context.Users
                    .OrderBy(u => u.Username)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return users.Select(MapToUserDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                return new List<UserDto>();
            }
        }

        public async Task<List<UserDto>> SearchUsersAsync(string searchTerm, int limit = 20)
        {
            try
            {
                var users = await _context.Users
                    .Where(u => u.Username.Contains(searchTerm) || u.Email.Contains(searchTerm))
                    .OrderBy(u => u.Username)
                    .Take(limit)
                    .ToListAsync();

                return users.Select(MapToUserDto).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users with term {SearchTerm}", searchTerm);
                return new List<UserDto>();
            }
        }

        public async Task<UserDto?> UpdateUserProfileAsync(int userId, UpdateProfileDto updateDto)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return null;

                if (!string.IsNullOrEmpty(updateDto.Username) && updateDto.Username != user.Username)
                {
                    var usernameExists = await _context.Users.AnyAsync(u => u.Username == updateDto.Username && u.Id != userId);
                    if (usernameExists)
                        throw new Exception("Username already taken");

                    user.Username = updateDto.Username;
                }

                if (!string.IsNullOrEmpty(updateDto.Email) && updateDto.Email != user.Email)
                {
                    var emailExists = await _context.Users.AnyAsync(u => u.Email == updateDto.Email && u.Id != userId);
                    if (emailExists)
                        throw new Exception("Email already registered");

                    user.Email = updateDto.Email;
                    user.EmailVerified = false; // Require re-verification
                }

                if (updateDto.AvatarUrl != null)
                    user.AvatarUrl = updateDto.AvatarUrl;

                user.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // Invalidate cache
                await _cacheService.RemoveAsync($"user_{userId}");

                return MapToUserDto(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user profile for user {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> UpdateAvatarAsync(int userId, string avatarUrl)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return false;

                user.AvatarUrl = avatarUrl;
                user.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                await _cacheService.RemoveAsync($"user_{userId}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating avatar for user {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> UpdateUserStatusAsync(int userId, bool isOnline)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return false;

                user.IsOnline = isOnline;
                user.LastSeen = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                await _cacheService.RemoveAsync($"user_{userId}");
                await _cacheService.RemoveAsync($"user_presence_{userId}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user status for user {UserId}", userId);
                return false;
            }
        }

        public async Task<UserPresenceDto?> GetUserPresenceAsync(int userId)
        {
            try
            {
                var cacheKey = $"user_presence_{userId}";
                var cachedPresence = await _cacheService.GetAsync<UserPresenceDto>(cacheKey);

                if (cachedPresence != null)
                    return cachedPresence;

                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return null;

                var presence = new UserPresenceDto
                {
                    UserId = userId,
                    IsOnline = user.IsOnline,
                    LastSeen = user.LastSeen
                };

                await _cacheService.SetAsync(cacheKey, presence, TimeSpan.FromSeconds(30));

                return presence;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user presence for user {UserId}", userId);
                return null;
            }
        }

        public async Task<List<UserPresenceDto>> GetMultipleUsersPresenceAsync(List<int> userIds)
        {
            try
            {
                var presences = new List<UserPresenceDto>();

                foreach (var userId in userIds)
                {
                    var presence = await GetUserPresenceAsync(userId);
                    if (presence != null)
                        presences.Add(presence);
                }

                return presences;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting multiple users presence");
                return new List<UserPresenceDto>();
            }
        }

        public async Task<bool> BlockUserAsync(int userId, int userToBlockId)
        {
            try
            {
                if (userId == userToBlockId)
                    return false;

                var block = new UserBlock
                {
                    UserId = userId,
                    BlockedUserId = userToBlockId,
                    BlockedAt = DateTime.UtcNow
                };

                _context.UserBlocks.Add(block);
                await _context.SaveChangesAsync();

                // Invalidate relevant caches
                await _cacheService.RemoveAsync($"user_blocks_{userId}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error blocking user {UserToBlockId} for user {UserId}", userToBlockId, userId);
                return false;
            }
        }

        public async Task<bool> UnblockUserAsync(int userId, int userToUnblockId)
        {
            try
            {
                var block = await _context.UserBlocks
                    .FirstOrDefaultAsync(b => b.UserId == userId && b.BlockedUserId == userToUnblockId);

                if (block == null)
                    return false;

                _context.UserBlocks.Remove(block);
                await _context.SaveChangesAsync();

                await _cacheService.RemoveAsync($"user_blocks_{userId}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unblocking user {UserToUnblockId} for user {UserId}", userToUnblockId, userId);
                return false;
            }
        }

        public async Task<List<UserDto>> GetBlockedUsersAsync(int userId)
        {
            try
            {
                var cacheKey = $"user_blocks_{userId}";
                var cachedBlocks = await _cacheService.GetAsync<List<UserDto>>(cacheKey);

                if (cachedBlocks != null)
                    return cachedBlocks;

                var blockedUsers = await _context.UserBlocks
                    .Where(b => b.UserId == userId)
                    .Include(b => b.BlockedUser)
                    .Select(b => b.BlockedUser)
                    .ToListAsync();

                var blockedDtos = blockedUsers
                    .Where(u => u != null)
                    .Select(u => MapToUserDto(u!))
                    .ToList();
                await _cacheService.SetAsync(cacheKey, blockedDtos, TimeSpan.FromMinutes(30));

                return blockedDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting blocked users for user {UserId}", userId);
                return new List<UserDto>();
            }
        }

        public async Task<bool> IsUserBlockedAsync(int userId, int targetUserId)
        {
            try
            {
                return await _context.UserBlocks
                    .AnyAsync(b => b.UserId == userId && b.BlockedUserId == targetUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {TargetUserId} is blocked by {UserId}", targetUserId, userId);
                return false;
            }
        }

        public async Task<bool> IsUsernameAvailableAsync(string username)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username);
                return user == null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking username availability for {Username}", username);
                return false;
            }
        }

        public async Task<bool> IsEmailAvailableAsync(string email)
        {
            try
            {
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == email);
                return user == null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking email availability for {Email}", email);
                return false;
            }
        }

        public async Task<UserStatisticsDto?> GetUserStatisticsAsync(int userId)
        {
            try
            {
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                    return null;

                var totalMessages = await _context.Messages
                    .CountAsync(m => m.SenderId == userId && !m.IsDeleted);

                var totalChats = await _context.Chats
                    .CountAsync(c => c.Participants.Any(p => p.UserId == userId));

                var totalGroups = await _context.GroupChats
                    .CountAsync(g => g.Members.Any(m => m.UserId == userId));

                var messagesByHour = await _context.Messages
                    .Where(m => m.SenderId == userId && !m.IsDeleted)
                    .GroupBy(m => m.SentAt.Hour)
                    .Select(g => new { Hour = g.Key, Count = g.Count() })
                    .ToListAsync();

                var mostActiveHour = messagesByHour
                    .OrderByDescending(x => x.Count)
                    .Select(x => x.Hour)
                    .FirstOrDefault();

                return new UserStatisticsDto
                {
                    UserId = userId,
                    TotalMessages = totalMessages,
                    TotalChats = totalChats,
                    TotalGroups = totalGroups,
                    MemberSince = user.CreatedAt,
                    AverageResponseTime = 0, // Would need complex calculation
                    MostActiveHour = mostActiveHour
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user statistics for user {UserId}", userId);
                return null;
            }
        }

        private UserDto MapToUserDto(User user)
        {
            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                AvatarUrl = user.AvatarUrl,
                IsOnline = user.IsOnline,
                LastSeen = user.LastSeen,
                CreatedAt = user.CreatedAt
            };
        }
    }
}
