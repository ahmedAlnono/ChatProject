namespace ChatApi.Models.DTOs
{
    public class CreateGroupDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsPrivate { get; set; } = false;
        public List<int> InitialMemberIds { get; set; } = [];
    }

    public class GroupChatDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? AvatarUrl { get; set; }
        public UserDto? CreatedBy { get; set; }
        public int MemberCount { get; set; }
        public GroupMemberRole UserRole { get; set; }
        public MessageDto? LastMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsPrivate { get; set; }
        public bool IsMuted { get; set; }
        public DateTime? MutedUntil { get; set; }
    }

    public class UpdateGroupDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? AvatarUrl { get; set; }
        public bool? IsPrivate { get; set; }
    }

    public class GroupMemberDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public GroupMemberRole Role { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsOnline { get; set; }
    }

    public class UpdateGroupSettingsDto
    {
        public bool? AllowMemberInvites { get; set; }
        public bool? AllowMemberMessages { get; set; }
        public bool? OnlyAdminsCanSendMedia { get; set; }
        public int? MessageRetentionDays { get; set; }
    }

    public class InviteCodeDto
    {
        public string Code { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public int MaxUses { get; set; }
        public int CurrentUses { get; set; }
        public bool IsActive { get; set; }
    }

    public class GroupStatisticsDto
    {
        public int GroupId { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public int TotalMembers { get; set; }
        public int TotalMessages { get; set; }
        public int TotalMediaMessages { get; set; }
        public Dictionary<GroupMemberRole, int> RoleDistribution { get; set; } = [];
        public List<KeyValuePair<int, int>> MostActiveMembers { get; set; } = [];
        public DateTime CreatedAt { get; set; }
        public DateTime? LastActiveAt { get; set; }
    }
    public class CreatePrivateChatDto
    {
        public int OtherUserId { get; set; }
    }

    public class MuteChatDto
    {
        public DateTime? MuteUntil { get; set; }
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

    public class EditMessageDto
    {
        public string Content { get; set; } = string.Empty;
    }

    public class AddReactionDto
    {
        public string Reaction { get; set; } = string.Empty;
    }
}

