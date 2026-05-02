// Services/Interfaces/IMessageService.cs
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface IMessageService
    {
        // CRUD Operations
        Task<MessageDto> SendMessageAsync(SendMessageDto sendMessageDto);
        Task<MessageDto?> GetMessageByIdAsync(int messageId);
        Task<List<MessageDto>> GetChatMessagesAsync(int chatId, int page = 1, int pageSize = 50, DateTime? before = null);
        Task<MessageDto?> EditMessageAsync(int messageId, int userId, string newContent);
        Task<bool> DeleteMessageAsync(int messageId, int userId, bool forEveryone = true);
        
        // Message Actions
        Task<bool> MarkMessageAsDeliveredAsync(int messageId, int userId);
        Task<bool> MarkMessageAsReadAsync(int messageId, int userId);
        Task<bool> MarkAllChatMessagesAsReadAsync(int chatId, int userId);
        Task<MessageReadStatusDto?> GetMessageReadStatusAsync(int messageId);
        
        // Reactions and Replies
        Task<bool> AddMessageReactionAsync(int messageId, int userId, string reaction);
        Task<bool> RemoveMessageReactionAsync(int messageId, int userId);
        Task<List<MessageReactionDto>> GetMessageReactionsAsync(int messageId);
        
        // Advanced Features
        Task<List<MessageDto>> SearchMessagesInChatAsync(int chatId, string searchTerm, int page = 1, int pageSize = 50);
        Task<List<MessageDto>> GetMentionedMessagesAsync(int userId, int page = 1, int pageSize = 50);
        Task<bool> ForwardMessageAsync(ForwardMessageDto forwardMessageDto);
        Task<MessageDto?> ReplyToMessageAsync(ReplyMessageDto replyMessageDto);
        Task<bool> PinMessageAsync(int messageId, int userId);
        Task<bool> UnpinMessageAsync(int messageId, int userId);
        Task<List<MessageDto>> GetPinnedMessagesAsync(int chatId);
        
        // Media Messages
        Task<MessageDto> SendMediaMessageAsync(SendMediaMessageDto sendMediaMessageDto, Stream fileStream);
        
        // Statistics
        Task<MessageStatisticsDto> GetMessageStatisticsAsync(int userId);
    }
}
