// Controllers/UsersController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ChatApi.Services.Interfaces;
using ChatApi.Models.DTOs;
using System.Security.Claims;

namespace ChatApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(
            IUserService userService,
            ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Get current user profile
        /// </summary>
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var user = await _userService.GetUserByIdAsync(userId.Value);
                if (user == null)
                    return NotFound(new { success = false, message = "User not found" });

                return Ok(new { success = true, data = user });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching user" });
            }
        }

        /// <summary>
        /// Get user by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUserById(int id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);
                if (user == null)
                    return NotFound(new { success = false, message = "User not found" });

                return Ok(new { success = true, data = user });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user {UserId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching user" });
            }
        }

        /// <summary>
        /// Search users by username or email
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchUsers(
            [FromQuery] string searchTerm,
            [FromQuery] int limit = 20,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    return Ok(new { success = true, data = new List<UserDto>() });
                }

                var currentUserId = GetUserId();
                var users = await _userService.SearchUsersAsync(searchTerm, limit);
                
                // Filter out current user if needed
                if (currentUserId.HasValue)
                {
                    users = users.Where(u => u.Id != currentUserId.Value).ToList();
                }
                
                return Ok(new { success = true, data = users });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users with term: {SearchTerm}", searchTerm);
                return StatusCode(500, new { success = false, message = "An error occurred while searching users" });
            }
        }

        /// <summary>
        /// Get all users (paginated)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            try
            {
                var users = await _userService.GetAllUsersAsync(page, pageSize);
                return Ok(new { success = true, data = users });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all users");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching users" });
            }
        }

        /// <summary>
        /// Update user profile
        /// </summary>
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto updateDto)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var user = await _userService.UpdateUserProfileAsync(userId.Value, updateDto);
                if (user == null)
                    return NotFound(new { success = false, message = "User not found" });

                return Ok(new { success = true, data = user, message = "Profile updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile for user {UserId}", GetUserId());
                return StatusCode(500, new { success = false, message = "An error occurred while updating profile" });
            }
        }

        /// <summary>
        /// Update user avatar
        /// </summary>
        [HttpPost("avatar")]
        public async Task<IActionResult> UpdateAvatar([FromBody] UpdateAvatarDto updateDto)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _userService.UpdateAvatarAsync(userId.Value, updateDto.AvatarUrl);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to update avatar" });

                return Ok(new { success = true, message = "Avatar updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating avatar for user {UserId}", GetUserId());
                return StatusCode(500, new { success = false, message = "An error occurred while updating avatar" });
            }
        }

        /// <summary>
        /// Get user presence (online status)
        /// </summary>
        [HttpGet("{id}/presence")]
        public async Task<IActionResult> GetUserPresence(int id)
        {
            try
            {
                var presence = await _userService.GetUserPresenceAsync(id);
                if (presence == null)
                    return NotFound(new { success = false, message = "User not found" });

                return Ok(new { success = true, data = presence });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting presence for user {UserId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching presence" });
            }
        }

        /// <summary>
        /// Get multiple users presence
        /// </summary>
        [HttpPost("presence/batch")]
        public async Task<IActionResult> GetMultipleUsersPresence([FromBody] List<int> userIds)
        {
            try
            {
                var presences = await _userService.GetMultipleUsersPresenceAsync(userIds);
                return Ok(new { success = true, data = presences });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting multiple users presence");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching presence" });
            }
        }

        /// <summary>
        /// Block a user
        /// </summary>
        [HttpPost("{id}/block")]
        public async Task<IActionResult> BlockUser(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                if (userId.Value == id)
                    return BadRequest(new { success = false, message = "Cannot block yourself" });

                var result = await _userService.BlockUserAsync(userId.Value, id);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to block user" });

                return Ok(new { success = true, message = "User blocked successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error blocking user {UserId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while blocking user" });
            }
        }

        /// <summary>
        /// Unblock a user
        /// </summary>
        [HttpPost("{id}/unblock")]
        public async Task<IActionResult> UnblockUser(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _userService.UnblockUserAsync(userId.Value, id);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to unblock user" });

                return Ok(new { success = true, message = "User unblocked successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unblocking user {UserId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while unblocking user" });
            }
        }

        /// <summary>
        /// Get blocked users list
        /// </summary>
        [HttpGet("blocks")]
        public async Task<IActionResult> GetBlockedUsers()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var blockedUsers = await _userService.GetBlockedUsersAsync(userId.Value);
                return Ok(new { success = true, data = blockedUsers });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting blocked users");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching blocked users" });
            }
        }

        /// <summary>
        /// Get user statistics
        /// </summary>
        [HttpGet("statistics")]
        public async Task<IActionResult> GetUserStatistics()
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var statistics = await _userService.GetUserStatisticsAsync(userId.Value);
                if (statistics == null)
                    return NotFound(new { success = false, message = "User not found" });

                return Ok(new { success = true, data = statistics });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting statistics for user {UserId}", GetUserId());
                return StatusCode(500, new { success = false, message = "An error occurred while fetching statistics" });
            }
        }

        /// <summary>
        /// Check if username is available
        /// </summary>
        [HttpGet("check-username")]
        public async Task<IActionResult> CheckUsernameAvailability([FromQuery] string username)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username))
                    return BadRequest(new { success = false, message = "Username is required" });

                var isAvailable = await _userService.IsUsernameAvailableAsync(username);
                return Ok(new { success = true, isAvailable, message = isAvailable ? "Username is available" : "Username is already taken" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking username availability");
                return StatusCode(500, new { success = false, message = "An error occurred while checking username" });
            }
        }

        /// <summary>
        /// Check if email is available
        /// </summary>
        [HttpGet("check-email")]
        public async Task<IActionResult> CheckEmailAvailability([FromQuery] string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                    return BadRequest(new { success = false, message = "Email is required" });

                var isAvailable = await _userService.IsEmailAvailableAsync(email);
                return Ok(new { success = true, isAvailable, message = isAvailable ? "Email is available" : "Email is already registered" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking email availability");
                return StatusCode(500, new { success = false, message = "An error occurred while checking email" });
            }
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            return null;
        }
    }

    public class UpdateAvatarDto
    {
        public string AvatarUrl { get; set; } = string.Empty;
    }
}