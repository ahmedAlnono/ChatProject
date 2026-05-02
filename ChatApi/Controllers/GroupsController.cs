// Controllers/GroupsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ChatApi.Services.Interfaces;
using ChatApi.Models.DTOs;
using ChatApi.Models;
using System.Security.Claims;

namespace ChatApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class GroupsController : ControllerBase
    {
        private readonly IGroupChatService _groupChatService;
        private readonly ILogger<GroupsController> _logger;

        public GroupsController(
            IGroupChatService groupChatService,
            ILogger<GroupsController> logger)
        {
            _groupChatService = groupChatService;
            _logger = logger;
        }

        /// <summary>
        /// Get all groups for the current user
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetUserGroups([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var groups = await _groupChatService.GetUserGroupsAsync(userId.Value, page, pageSize);
                return Ok(new { success = true, data = groups });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user groups");
                return StatusCode(500, new { success = false, message = "An error occurred while fetching groups" });
            }
        }

        /// <summary>
        /// Get a specific group by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetGroupById(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var group = await _groupChatService.GetGroupByIdAsync(id, userId.Value);
                if (group == null)
                    return NotFound(new { success = false, message = "Group not found" });

                return Ok(new { success = true, data = group });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching group" });
            }
        }

        /// <summary>
        /// Create a new group
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateGroup([FromBody] CreateGroupDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var group = await _groupChatService.CreateGroupAsync(request, userId.Value);
                return Ok(new { success = true, data = group, message = "Group created successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating group");
                return StatusCode(500, new { success = false, message = "An error occurred while creating group" });
            }
        }

        /// <summary>
        /// Update a group
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateGroupDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var group = await _groupChatService.UpdateGroupAsync(id, userId.Value, request);
                if (group == null)
                    return NotFound(new { success = false, message = "Group not found or you don't have permission" });

                return Ok(new { success = true, data = group, message = "Group updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while updating group" });
            }
        }

        /// <summary>
        /// Delete a group
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteGroup(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.DeleteGroupAsync(id, userId.Value);
                if (!result)
                    return NotFound(new { success = false, message = "Group not found or you don't have permission" });

                return Ok(new { success = true, message = "Group deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while deleting group" });
            }
        }

        /// <summary>
        /// Get group members
        /// </summary>
        [HttpGet("{id}/members")]
        public async Task<IActionResult> GetGroupMembers(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var members = await _groupChatService.GetGroupMembersAsync(id, page, pageSize);
                return Ok(new { success = true, data = members });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting members for group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching members" });
            }
        }

        /// <summary>
        /// Add members to a group
        /// </summary>
        [HttpPost("{id}/members")]
        public async Task<IActionResult> AddMembers(int id, [FromBody] AddMembersDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.AddMembersToGroupAsync(id, userId.Value, request.MemberIds);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to add members" });

                return Ok(new { success = true, message = "Members added successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding members to group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while adding members" });
            }
        }

        /// <summary>
        /// Remove a member from a group
        /// </summary>
        [HttpDelete("{id}/members/{memberId}")]
        public async Task<IActionResult> RemoveMember(int id, int memberId)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.RemoveMemberFromGroupAsync(id, userId.Value, memberId);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to remove member" });

                return Ok(new { success = true, message = "Member removed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing member from group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while removing member" });
            }
        }

        /// <summary>
        /// Leave a group
        /// </summary>
        [HttpPost("{id}/leave")]
        public async Task<IActionResult> LeaveGroup(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.LeaveGroupAsync(id, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to leave group" });

                return Ok(new { success = true, message = "Left group successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while leaving group" });
            }
        }

        /// <summary>
        /// Update member role
        /// </summary>
        [HttpPut("{id}/members/{memberId}/role")]
        public async Task<IActionResult> UpdateMemberRole(int id, int memberId, [FromBody] UpdateRoleDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.UpdateMemberRoleAsync(id, userId.Value, memberId, request.Role);
                if (!result)
                    return BadRequest(new { success = false, message = "Failed to update role" });

                return Ok(new { success = true, message = "Role updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating member role in group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while updating role" });
            }
        }

        /// <summary>
        /// Generate invite code for group
        /// </summary>
        [HttpPost("{id}/invite-code")]
        public async Task<IActionResult> GenerateInviteCode(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var inviteCode = await _groupChatService.GenerateInviteCodeAsync(id, userId.Value);
                if (string.IsNullOrEmpty(inviteCode))
                    return BadRequest(new { success = false, message = "Failed to generate invite code" });

                return Ok(new { success = true, data = new { inviteCode }, message = "Invite code generated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating invite code for group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while generating invite code" });
            }
        }

        /// <summary>
        /// Join group by invite code
        /// </summary>
        [HttpPost("join")]
        public async Task<IActionResult> JoinGroupByInviteCode([FromBody] JoinGroupDto request)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var result = await _groupChatService.JoinGroupByInviteCodeAsync(request.InviteCode, userId.Value);
                if (!result)
                    return BadRequest(new { success = false, message = "Invalid or expired invite code" });

                return Ok(new { success = true, message = "Joined group successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining group by invite code");
                return StatusCode(500, new { success = false, message = "An error occurred while joining group" });
            }
        }

        /// <summary>
        /// Search public groups
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchGroups([FromQuery] string term, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            try
            {
                var groups = await _groupChatService.SearchPublicGroupsAsync(term, page, pageSize);
                return Ok(new { success = true, data = groups });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching groups");
                return StatusCode(500, new { success = false, message = "An error occurred while searching groups" });
            }
        }

        /// <summary>
        /// Get group statistics
        /// </summary>
        [HttpGet("{id}/statistics")]
        public async Task<IActionResult> GetGroupStatistics(int id)
        {
            try
            {
                var userId = GetUserId();
                if (!userId.HasValue)
                    return Unauthorized(new { success = false, message = "User not authenticated" });

                var stats = await _groupChatService.GetGroupStatisticsAsync(id, userId.Value);
                if (stats == null)
                    return NotFound(new { success = false, message = "Group not found" });

                return Ok(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting statistics for group {GroupId}", id);
                return StatusCode(500, new { success = false, message = "An error occurred while fetching statistics" });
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

    public class AddMembersDto
    {
        public List<int> MemberIds { get; set; } = new();
    }

    public class UpdateRoleDto
    {
        public GroupMemberRole Role { get; set; }
    }

    public class JoinGroupDto
    {
        public string InviteCode { get; set; } = string.Empty;
    }
}