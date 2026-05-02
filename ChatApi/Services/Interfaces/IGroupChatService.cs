// Services/Interfaces/IGroupChatService.cs
using ChatApi.Models;
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface IGroupChatService
    {
        // Group CRUD
        Task<GroupChatDto> CreateGroupAsync(CreateGroupDto createGroupDto, int creatorId);
        Task<GroupChatDto> GetGroupByIdAsync(int groupId, int userId);
        Task<List<GroupChatDto>> GetUserGroupsAsync(int userId, int page = 1, int pageSize = 20);
        Task<GroupChatDto> UpdateGroupAsync(int groupId, int userId, UpdateGroupDto updateGroupDto);
        Task<bool> DeleteGroupAsync(int groupId, int userId);
        
        // Member Management
        Task<bool> AddMembersToGroupAsync(int groupId, int adminId, List<int> memberIds);
        Task<bool> RemoveMemberFromGroupAsync(int groupId, int adminId, int memberId);
        Task<bool> LeaveGroupAsync(int groupId, int userId);
        Task<bool> UpdateMemberRoleAsync(int groupId, int adminId, int memberId, GroupMemberRole newRole);
        Task<List<GroupMemberDto>> GetGroupMembersAsync(int groupId, int page = 1, int pageSize = 50);
        Task<GroupMemberDto?> GetMemberInfoAsync(int groupId, int memberId);
        
        // Group Settings
        Task<bool> UpdateGroupSettingsAsync(int groupId, int adminId, UpdateGroupSettingsDto settingsDto);
        Task<bool> MuteGroupForUserAsync(int groupId, int userId, DateTime? muteUntil);
        Task<bool> IsGroupMutedAsync(int groupId, int userId);
        
        // Invite System
        Task<string?> GenerateInviteCodeAsync(int groupId, int adminId, DateTime? expiresAt = null);
        Task<bool> JoinGroupByInviteCodeAsync(string inviteCode, int userId);
        Task<bool> RevokeInviteCodeAsync(int groupId, int adminId, string inviteCode);
        Task<List<InviteCodeDto>> GetGroupInviteCodesAsync(int groupId, int adminId);
        
        // Group Search
        Task<List<GroupChatDto>> SearchPublicGroupsAsync(string searchTerm, int page = 1, int pageSize = 20);
        Task<List<GroupChatDto>> DiscoverGroupsAsync(int userId, int page = 1, int pageSize = 20);
        
        // Statistics
        Task<GroupStatisticsDto?> GetGroupStatisticsAsync(int groupId, int userId);
    }
}
