// Services/Implementations/GroupChatService.cs
using ChatApi.Data;
using ChatApi.Models;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApi.Services.Implementations
{
    public class GroupChatService : IGroupChatService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<GroupChatService> _logger;
        private readonly ICacheService _cacheService;
        private readonly IMessageService _messageService;

        public GroupChatService(
            ApplicationDbContext context,
            ILogger<GroupChatService> logger,
            ICacheService cacheService,
            IMessageService messageService)
        {
            _context = context;
            _logger = logger;
            _cacheService = cacheService;
            _messageService = messageService;
        }

        public async Task<GroupChatDto> CreateGroupAsync(CreateGroupDto createGroupDto, int creatorId)
        {
            try
            {
                var group = new GroupChat
                {
                    Name = createGroupDto.Name,
                    Description = createGroupDto.Description,
                    IsPrivate = createGroupDto.IsPrivate,
                    CreatedByUserId = creatorId,
                    CreatedAt = DateTime.UtcNow,
                    Members = new List<GroupChatMember>
                    {
                        new GroupChatMember
                        {
                            UserId = creatorId,
                            Role = GroupMemberRole.Admin,
                            JoinedAt = DateTime.UtcNow
                        }
                    }
                };

                // Add initial members
                if (createGroupDto.InitialMemberIds != null)
                {
                    foreach (var memberId in createGroupDto.InitialMemberIds.Distinct())
                    {
                        if (memberId != creatorId)
                        {
                            group.Members.Add(new GroupChatMember
                            {
                                UserId = memberId,
                                Role = GroupMemberRole.Member,
                                JoinedAt = DateTime.UtcNow
                            });
                        }
                    }
                }

                _context.GroupChats.Add(group);
                await _context.SaveChangesAsync();

                return await MapToGroupChatDto(group, creatorId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating group chat");
                throw;
            }
        }

        public async Task<GroupChatDto> GetGroupByIdAsync(int groupId, int userId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                        .ThenInclude(m => m.User)
                    .Include(g => g.CreatedByUser)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    throw new Exception("Group not found");

                var isMember = group.Members.Any(m => m.UserId == userId);
                if (!isMember && group.IsPrivate)
                    throw new Exception("Access denied");

                return await MapToGroupChatDto(group, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group {GroupId}", groupId);
                throw;
            }
        }

        public async Task<List<GroupChatDto>> GetUserGroupsAsync(int userId, int page = 1, int pageSize = 20)
        {
            try
            {
                var groups = await _context.GroupChats
                    .Include(g => g.Members)
                    .Include(g => g.CreatedByUser)
                    .Where(g => g.Members.Any(m => m.UserId == userId))
                    .OrderByDescending(g => g.LastMessageAt ?? g.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var groupDtos = new List<GroupChatDto>();
                foreach (var group in groups)
                {
                    groupDtos.Add(await MapToGroupChatDto(group, userId));
                }

                return groupDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting groups for user {UserId}", userId);
                throw;
            }
        }

        public async Task<GroupChatDto> UpdateGroupAsync(int groupId, int userId, UpdateGroupDto updateGroupDto)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    throw new Exception("Group not found");

                var isAdmin = group.Members.Any(m => m.UserId == userId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    throw new Exception("Only admins can update group settings");

                if (!string.IsNullOrEmpty(updateGroupDto.Name))
                    group.Name = updateGroupDto.Name;

                if (updateGroupDto.Description != null)
                    group.Description = updateGroupDto.Description;

                if (updateGroupDto.AvatarUrl != null)
                    group.AvatarUrl = updateGroupDto.AvatarUrl;

                if (updateGroupDto.IsPrivate.HasValue)
                    group.IsPrivate = updateGroupDto.IsPrivate.Value;

                await _context.SaveChangesAsync();

                return await MapToGroupChatDto(group, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating group {GroupId}", groupId);
                throw;
            }
        }

        public async Task<bool> DeleteGroupAsync(int groupId, int userId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var isCreator = group.CreatedByUserId == userId;
                if (!isCreator)
                    return false;

                _context.GroupChats.Remove(group);
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting group {GroupId}", groupId);
                return false;
            }
        }

        public async Task<bool> AddMembersToGroupAsync(int groupId, int adminId, List<int> memberIds)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return false;

                foreach (var memberId in memberIds.Distinct())
                {
                    if (!group.Members.Any(m => m.UserId == memberId))
                    {
                        group.Members.Add(new GroupChatMember
                        {
                            UserId = memberId,
                            Role = GroupMemberRole.Member,
                            JoinedAt = DateTime.UtcNow
                        });
                    }
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding members to group {GroupId}", groupId);
                return false;
            }
        }

        public async Task<bool> RemoveMemberFromGroupAsync(int groupId, int adminId, int memberId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return false;

                var member = group.Members.FirstOrDefault(m => m.UserId == memberId);
                if (member != null)
                {
                    group.Members.Remove(member);
                    await _context.SaveChangesAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing member from group {GroupId}", groupId);
                return false;
            }
        }

        public async Task<bool> LeaveGroupAsync(int groupId, int userId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var member = group.Members.FirstOrDefault(m => m.UserId == userId);
                if (member != null)
                {
                    group.Members.Remove(member);
                    
                    // If group becomes empty, consider deleting it
                    if (group.Members.Count == 0)
                    {
                        _context.GroupChats.Remove(group);
                    }
                    
                    await _context.SaveChangesAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving group {GroupId}", groupId);
                return false;
            }
        }

        public async Task<bool> UpdateMemberRoleAsync(int groupId, int adminId, int memberId, GroupMemberRole newRole)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return false;

                var member = group.Members.FirstOrDefault(m => m.UserId == memberId);
                if (member != null)
                {
                    member.Role = newRole;
                    await _context.SaveChangesAsync();
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating member role in group {GroupId}", groupId);
                return false;
            }
        }

        public async Task<List<GroupMemberDto>> GetGroupMembersAsync(int groupId, int page = 1, int pageSize = 50)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                        .ThenInclude(m => m.User)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return new List<GroupMemberDto>();

                return group.Members
                    .Where(m => m.User != null)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(m => new GroupMemberDto
                    {
                        UserId = m.User!.Id,
                        Username = m.User.Username,
                        AvatarUrl = m.User.AvatarUrl,
                        Role = m.Role,
                        JoinedAt = m.JoinedAt,
                        IsOnline = m.User.IsOnline
                    }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group members for {GroupId}", groupId);
                return new List<GroupMemberDto>();
            }
        }

        public async Task<GroupMemberDto?> GetMemberInfoAsync(int groupId, int memberId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                        .ThenInclude(m => m.User)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                var member = group?.Members.FirstOrDefault(m => m.UserId == memberId);
                
                if (member?.User == null)
                    return null;

                return new GroupMemberDto
                {
                    UserId = member.User.Id,
                    Username = member.User.Username,
                    AvatarUrl = member.User.AvatarUrl,
                    Role = member.Role,
                    JoinedAt = member.JoinedAt,
                    IsOnline = member.User.IsOnline
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting member info");
                return null;
            }
        }

        public async Task<bool> UpdateGroupSettingsAsync(int groupId, int adminId, UpdateGroupSettingsDto settingsDto)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return false;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return false;

                // Store settings in cache or a separate settings table
                var settingsKey = $"group_settings_{groupId}";
                await _cacheService.SetAsync(settingsKey, settingsDto, TimeSpan.FromDays(30));

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating group settings");
                return false;
            }
        }

        public async Task<bool> MuteGroupForUserAsync(int groupId, int userId, DateTime? muteUntil)
        {
            try
            {
                var muteKey = $"group_muted_{userId}_{groupId}";
                var muteTime = muteUntil ?? DateTime.UtcNow.AddDays(7);
                await _cacheService.SetAsync(muteKey, true, muteTime - DateTime.UtcNow);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error muting group for user");
                return false;
            }
        }

        public async Task<bool> IsGroupMutedAsync(int groupId, int userId)
        {
            var muteKey = $"group_muted_{userId}_{groupId}";
            return await _cacheService.ExistsAsync(muteKey);
        }

        public async Task<string?> GenerateInviteCodeAsync(int groupId, int adminId, DateTime? expiresAt = null)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return null;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return null;

                var inviteCode = Convert.ToBase64String(Guid.NewGuid().ToByteArray())
                    .Replace("=", "")
                    .Replace("+", "")
                    .Replace("/", "")
                    .Substring(0, 12);

                group.InviteCode = inviteCode;
                await _context.SaveChangesAsync();

                return inviteCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating invite code for group {GroupId}", groupId);
                return null;
            }
        }

        public async Task<bool> JoinGroupByInviteCodeAsync(string inviteCode, int userId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.InviteCode == inviteCode);

                if (group == null)
                    return false;

                if (group.Members.Any(m => m.UserId == userId))
                    return true; // Already a member

                group.Members.Add(new GroupChatMember
                {
                    UserId = userId,
                    Role = GroupMemberRole.Member,
                    JoinedAt = DateTime.UtcNow
                });

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error joining group by invite code");
                return false;
            }
        }

        public async Task<bool> RevokeInviteCodeAsync(int groupId, int adminId, string inviteCode)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .FirstOrDefaultAsync(g => g.Id == groupId && g.InviteCode == inviteCode);

                if (group == null)
                    return false;

                var isAdmin = group.Members.Any(m => m.UserId == adminId && m.Role == GroupMemberRole.Admin);
                if (!isAdmin)
                    return false;

                group.InviteCode = null;
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking invite code");
                return false;
            }
        }

        public async Task<List<InviteCodeDto>> GetGroupInviteCodesAsync(int groupId, int adminId)
        {
            try
            {
                var group = await _context.GroupChats
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null || string.IsNullOrEmpty(group.InviteCode))
                    return new List<InviteCodeDto>();

                return new List<InviteCodeDto>
                {
                    new InviteCodeDto
                    {
                        Code = group.InviteCode,
                        CreatedAt = group.CreatedAt,
                        ExpiresAt = null,
                        MaxUses = 0,
                        CurrentUses = 0,
                        IsActive = true
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invite codes");
                return new List<InviteCodeDto>();
            }
        }

        public async Task<List<GroupChatDto>> SearchPublicGroupsAsync(string searchTerm, int page = 1, int pageSize = 20)
        {
            try
            {
                var groups = await _context.GroupChats
                    .Where(g => !g.IsPrivate && (g.Name.Contains(searchTerm) || (g.Description != null && g.Description.Contains(searchTerm))))
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var groupDtos = new List<GroupChatDto>();
                foreach (var group in groups)
                {
                    groupDtos.Add(await MapToGroupChatDto(group, null));
                }

                return groupDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching public groups");
                return new List<GroupChatDto>();
            }
        }

        public async Task<List<GroupChatDto>> DiscoverGroupsAsync(int userId, int page = 1, int pageSize = 20)
        {
            // Suggest groups based on user's interests or mutual members
            return await SearchPublicGroupsAsync("", page, pageSize);
        }

        public async Task<GroupStatisticsDto?> GetGroupStatisticsAsync(int groupId, int userId)
        {
            try
            {
                var group = await _context.GroupChats
                    .Include(g => g.Members)
                    .Include(g => g.Messages)
                    .FirstOrDefaultAsync(g => g.Id == groupId);

                if (group == null)
                    return null;

                var roleDistribution = group.Members
                    .GroupBy(m => m.Role)
                    .ToDictionary(g => g.Key, g => g.Count());

                var activeMembers = group.Messages
                    .GroupBy(m => m.SenderId)
                    .OrderByDescending(g => g.Count())
                    .Take(10)
                    .Select(g => new KeyValuePair<int, int>(g.Key, g.Count()))
                    .ToList();

                return new GroupStatisticsDto
                {
                    GroupId = groupId,
                    GroupName = group.Name,
                    TotalMembers = group.Members.Count,
                    TotalMessages = group.Messages.Count,
                    TotalMediaMessages = group.Messages.Count(m => m.Type != MessageType.Text),
                    RoleDistribution = roleDistribution,
                    MostActiveMembers = activeMembers,
                    CreatedAt = group.CreatedAt,
                    LastActiveAt = group.LastMessageAt
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group statistics");
                return null;
            }
        }

        private async Task<GroupChatDto> MapToGroupChatDto(GroupChat group, int? currentUserId)
        {
            var userRole = GroupMemberRole.Member;
            var isMuted = false;
            
            if (currentUserId.HasValue)
            {
                var member = group.Members.FirstOrDefault(m => m.UserId == currentUserId.Value);
                userRole = member?.Role ?? GroupMemberRole.Member;
                isMuted = await IsGroupMutedAsync(group.Id, currentUserId.Value);
            }

            var lastMessage = group.Messages?.OrderByDescending(m => m.SentAt).FirstOrDefault();

            return new GroupChatDto
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                AvatarUrl = group.AvatarUrl,
                CreatedBy = group.CreatedByUser != null ? new UserDto
                {
                    Id = group.CreatedByUser.Id,
                    Username = group.CreatedByUser.Username,
                    Email = group.CreatedByUser.Email,
                    AvatarUrl = group.CreatedByUser.AvatarUrl
                } : null,
                MemberCount = group.Members?.Count ?? 0,
                UserRole = userRole,
                LastMessage = lastMessage != null ? await _messageService.GetMessageByIdAsync(lastMessage.Id) : null,
                CreatedAt = group.CreatedAt,
                IsPrivate = group.IsPrivate,
                IsMuted = isMuted
            };
        }
    }
}
