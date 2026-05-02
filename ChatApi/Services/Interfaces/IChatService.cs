// Services/Interfaces/IChatService.cs
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface IChatService
    {
        Task<ChatDto> GetOrCreatePrivateChatAsync(int userId1, int userId2);
        Task<ChatDto> GetChatByIdAsync(int chatId, int currentUserId);
        Task<List<ChatDto>> GetUserChatsAsync(int userId, int page = 1, int pageSize = 20);
        Task<bool> DeleteChatAsync(int chatId, int userId);
        Task<bool> ArchiveChatAsync(int chatId, int userId);
        Task<bool> MuteChatAsync(int chatId, int userId, DateTime? muteUntil);
        Task<bool> IsChatMutedAsync(int chatId, int userId);
        Task<ChatParticipantsDto> GetChatParticipantsAsync(int chatId);
        Task<bool> LeaveChatAsync(int chatId, int userId);
        Task<ChatSearchResultDto> SearchChatsAsync(int userId, string searchTerm, int page = 1, int pageSize = 20);
        Task<ChatStatisticsDto> GetChatStatisticsAsync(int chatId);
        Task<bool> MuteGroupForUserAsync(int groupId, int userId, DateTime? muteUntil);
        Task<GroupChatDto?> GetGroupChatAsync(int groupId);
        Task<List<GroupMemberDto>> GetGroupMembersAsync(int groupId, int page = 1, int pageSize = 50);
    }
}
