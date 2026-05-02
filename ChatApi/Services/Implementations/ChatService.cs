// Services/Implementations/ChatService.cs
using ChatApi.Data;
using ChatApi.Models;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApi.Services.Implementations
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatService> _logger;
        private readonly IMessageService _messageService;
        private readonly ICacheService _cacheService;
        private readonly IGroupChatService _groupChatService;

        public ChatService(
            ApplicationDbContext context,
            ILogger<ChatService> logger,
            IMessageService messageService,
            ICacheService cacheService,
            IGroupChatService groupChatService)
        {
            _context = context;
            _logger = logger;
            _messageService = messageService;
            _cacheService = cacheService;
            _groupChatService = groupChatService;
        }

        public async Task<ChatDto> GetOrCreatePrivateChatAsync(int userId1, int userId2)
        {
            try
            {
                // Check if chat already exists
                var existingChat = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages)
                        .ThenInclude(m => m.Sender)
                    .FirstOrDefaultAsync(c => c.Participants.Any(p => p.UserId == userId1) &&
                                              c.Participants.Any(p => p.UserId == userId2) &&
                                              c.Participants.Count() == 2);

                if (existingChat != null)
                {
                    return await MapToChatDto(existingChat, userId1);
                }

                // Create new chat
                var chat = new Chat
                {
                    CreatedAt = DateTime.UtcNow,
                    Participants =
                    [
                        new ChatParticipant { UserId = userId1, JoinedAt = DateTime.UtcNow },
                        new ChatParticipant { UserId = userId2, JoinedAt = DateTime.UtcNow }
                    ]
                };

                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();

                var createdChat = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages)
                        .ThenInclude(m => m.Sender)
                    .FirstOrDefaultAsync(c => c.Id == chat.Id);

                if (createdChat == null)
                    throw new Exception("Failed to load created chat");

                return await MapToChatDto(createdChat, userId1);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating private chat between {UserId1} and {UserId2}", userId1, userId2);
                throw;
            }
        }

        public async Task<ChatDto> GetChatByIdAsync(int chatId, int currentUserId)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages)
                        .ThenInclude(m => m.Sender)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    throw new Exception("Chat not found");

                if (!chat.Participants.Any(p => p.UserId == currentUserId))
                    throw new Exception("User is not a participant in this chat");

                return await MapToChatDto(chat, currentUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chat {ChatId}", chatId);
                throw;
            }
        }

        public async Task<List<ChatDto>> GetUserChatsAsync(int userId, int page = 1, int pageSize = 20)
        {
            try
            {
                var chats = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages)
                        .ThenInclude(m => m.Sender)
                    .Where(c => c.Participants.Any(p => p.UserId == userId))
                    .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
                    .Reverse()
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var chatDtos = new List<ChatDto>();
                foreach (var chat in chats)
                {
                    var unreadCount = await _context.Messages
                        .CountAsync(m => m.ChatId == chat.Id && 
                                        m.Status != MessageStatus.Read &&
                                        m.SenderId != userId);

                    var dto = await MapToChatDto(chat, userId);
                    dto.UnreadCount = unreadCount;
                    chatDtos.Add(dto);
                }

                return chatDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chats for user {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> DeleteChatAsync(int chatId, int userId)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    return false;

                if (!chat.Participants.Any(p => p.UserId == userId))
                    return false;

                _context.Chats.Remove(chat);
                await _context.SaveChangesAsync();

                await _cacheService.RemoveAsync($"recent_messages_{chatId}");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting chat {ChatId}", chatId);
                return false;
            }
        }

        public async Task<bool> ArchiveChatAsync(int chatId, int userId)
        {
            try
            {
                var key = $"archived_chat_{userId}_{chatId}";
                await _cacheService.SetAsync(key, true, TimeSpan.FromDays(30));
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error archiving chat {ChatId}", chatId);
                return false;
            }
        }

        public async Task<bool> MuteChatAsync(int chatId, int userId, DateTime? muteUntil)
        {
            try
            {
                var key = $"muted_chat_{userId}_{chatId}";
                var muteTime = muteUntil ?? DateTime.UtcNow.AddDays(7);
                await _cacheService.SetAsync(key, true, muteTime - DateTime.UtcNow);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error muting chat {ChatId}", chatId);
                return false;
            }
        }

        public async Task<bool> IsChatMutedAsync(int chatId, int userId)
        {
            var key = $"muted_chat_{userId}_{chatId}";
            return await _cacheService.ExistsAsync(key);
        }

        public async Task<ChatParticipantsDto> GetChatParticipantsAsync(int chatId)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    throw new Exception("Chat not found");

                var participants = chat.Participants.Select(p => new UserDto
                {
                    Id = p.User.Id,
                    Username = p.User.Username,
                    Email = p.User.Email,
                    AvatarUrl = p.User.AvatarUrl,
                    IsOnline = p.User.IsOnline,
                    LastSeen = p.User.LastSeen
                }).ToList();

                return new ChatParticipantsDto
                {
                    ChatId = chatId,
                    Participants = participants,
                    TotalCount = participants.Count
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting participants for chat {ChatId}", chatId);
                throw;
            }
        }

        public async Task<bool> LeaveChatAsync(int chatId, int userId)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    return false;

                var participant = chat.Participants.FirstOrDefault(p => p.UserId == userId);
                if (participant == null)
                    return false;

                chat.Participants.Remove(participant);
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error leaving chat {ChatId}", chatId);
                return false;
            }
        }

        public async Task<ChatSearchResultDto> SearchChatsAsync(int userId, string searchTerm, int page = 1, int pageSize = 20)
        {
            try
            {
                var chats = await _context.Chats
                    .Include(c => c.Participants)
                        .ThenInclude(p => p.User)
                    .Include(c => c.Messages)
                    .Where(c => c.Participants.Any(p => p.UserId == userId) &&
                               (c.Participants.Any(p => p.User.Username.Contains(searchTerm)) ||
                                c.Messages.Any(m => m.Content.Contains(searchTerm))))
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize + 1)
                    .ToListAsync();

                var hasMore = chats.Count > pageSize;
                var pageChats = chats.Take(pageSize).ToList();

                var chatDtos = new List<ChatDto>();
                foreach (var chat in pageChats)
                {
                    chatDtos.Add(await MapToChatDto(chat, userId));
                }

                return new ChatSearchResultDto
                {
                    Chats = chatDtos,
                    TotalCount = await _context.Chats.CountAsync(c => c.Participants.Any(p => p.UserId == userId)),
                    CurrentPage = page,
                    PageSize = pageSize,
                    HasMore = hasMore
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching chats for user {UserId}", userId);
                throw;
            }
        }

        public async Task<ChatStatisticsDto> GetChatStatisticsAsync(int chatId)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                    .Include(c => c.Messages)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    throw new Exception("Chat not found");

                var messagesPerUser = chat.Messages
                    .GroupBy(m => m.SenderId)
                    .ToDictionary(g => g.Key, g => g.Count());

                var messagesPerDay = chat.Messages
                    .GroupBy(m => m.SentAt.Date)
                    .ToDictionary(g => g.Key, g => g.Count());

                return new ChatStatisticsDto
                {
                    ChatId = chatId,
                    TotalMessages = chat.Messages.Count,
                    TotalParticipants = chat.Participants.Count,
                    CreatedAt = chat.CreatedAt,
                    LastActiveAt = chat.LastMessageAt,
                    MessagesPerUser = messagesPerUser,
                    MessagesPerDay = messagesPerDay
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting statistics for chat {ChatId}", chatId);
                throw;
            }
        }

        public async Task<bool> MuteGroupForUserAsync(int groupId, int userId, DateTime? muteUntil)
        {
            return await _groupChatService.MuteGroupForUserAsync(groupId, userId, muteUntil);
        }

        public async Task<GroupChatDto?> GetGroupChatAsync(int groupId)
        {
            try
            {
                return await _context.GroupChats
                    .Where(g => g.Id == groupId)
                    .Select(g => new GroupChatDto
                    {
                        Id = g.Id,
                        Name = g.Name,
                        Description = g.Description,
                        AvatarUrl = g.AvatarUrl,
                        CreatedAt = g.CreatedAt,
                        IsPrivate = g.IsPrivate,
                        MemberCount = g.Members.Count,
                        UserRole = GroupMemberRole.Member
                    })
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group chat {GroupId}", groupId);
                return null;
            }
        }

        public async Task<List<GroupMemberDto>> GetGroupMembersAsync(int groupId, int page = 1, int pageSize = 50)
        {
            return await _groupChatService.GetGroupMembersAsync(groupId, page, pageSize);
        }

        private async Task<ChatDto> MapToChatDto(Chat chat, int currentUserId)
        {
            var participants = chat.Participants ?? [];
            var messages = chat.Messages ?? [];
            var lastMessage = messages.OrderByDescending(m => m.SentAt).FirstOrDefault();

            return new ChatDto
            {
                Id = chat.Id,
                Participants = participants
                    .Where(p => p.User != null)
                    .Select(p => new UserDto
                {
                    Id = p.User!.Id,
                    Username = p.User.Username,
                    Email = p.User.Email,
                    AvatarUrl = p.User.AvatarUrl,
                    IsOnline = p.User.IsOnline,
                    LastSeen = p.User.LastSeen
                }).ToList(),
                LastMessage = lastMessage != null ? await _messageService.GetMessageByIdAsync(lastMessage.Id) : null,
                UnreadCount = 0, // Will be set by caller
                CreatedAt = chat.CreatedAt,
                LastMessageAt = chat.LastMessageAt,
                IsMuted = await IsChatMutedAsync(chat.Id, currentUserId),
                IsArchived = false
            };
        }
    }
}
