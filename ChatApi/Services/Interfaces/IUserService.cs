// Services/Interfaces/IUserService.cs
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface IUserService
    {
        Task<UserDto?> GetUserByIdAsync(int userId);
        Task<UserDto?> GetUserByUsernameAsync(string username);
        Task<UserDto?> GetUserByEmailAsync(string email);
        Task<List<UserDto>> GetAllUsersAsync(int page = 1, int pageSize = 50);
        Task<List<UserDto>> SearchUsersAsync(string searchTerm, int limit = 20);
        Task<UserDto?> UpdateUserProfileAsync(int userId, UpdateProfileDto updateDto);
        Task<bool> UpdateAvatarAsync(int userId, string avatarUrl);
        Task<bool> UpdateUserStatusAsync(int userId, bool isOnline);
        Task<UserPresenceDto?> GetUserPresenceAsync(int userId);
        Task<List<UserPresenceDto>> GetMultipleUsersPresenceAsync(List<int> userIds);
        Task<bool> BlockUserAsync(int userId, int userToBlockId);
        Task<bool> UnblockUserAsync(int userId, int userToUnblockId);
        Task<List<UserDto>> GetBlockedUsersAsync(int userId);
        Task<bool> IsUserBlockedAsync(int userId, int targetUserId);
        Task<UserStatisticsDto?> GetUserStatisticsAsync(int userId);

        Task<bool> IsUsernameAvailableAsync(string username);
        Task<bool> IsEmailAvailableAsync(string email);
    }
}
