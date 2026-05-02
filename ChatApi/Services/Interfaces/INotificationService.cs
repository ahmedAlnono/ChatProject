// Services/Interfaces/INotificationService.cs
using ChatApi.Models.DTOs;

namespace ChatApi.Services.Interfaces
{
    public interface INotificationService
    {
        // Send Notifications
        Task SendUserNotificationAsync(int userId, NotificationDto notification);
        Task SendGroupNotificationAsync(int groupId, NotificationDto notification);
        Task BroadcastSystemNotificationAsync(NotificationDto notification);
        
        // Get Notifications
        Task<List<NotificationDto>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 50, bool unreadOnly = false);
        Task<int> GetUnreadNotificationCountAsync(int userId);
        
        // Manage Notifications
        Task<bool> MarkNotificationAsReadAsync(int notificationId, int userId);
        Task<bool> MarkAllNotificationsAsReadAsync(int userId);
        Task<bool> DeleteNotificationAsync(int notificationId, int userId);
        Task<bool> ClearAllNotificationsAsync(int userId);
        
        // Notification Preferences
        Task<NotificationPreferencesDto> GetUserNotificationPreferencesAsync(int userId);
        Task<bool> UpdateNotificationPreferencesAsync(int userId, UpdateNotificationPreferencesDto preferencesDto);
        
        // Real-time Notification Types
        Task NotifyNewMessageAsync(MessageDto message, List<int> recipientIds);
        Task NotifyTypingAsync(int chatId, int userId, bool isTyping);
        Task NotifyUserOnlineAsync(int userId);
        Task NotifyUserOfflineAsync(int userId);
        Task NotifyGroupMemberJoinedAsync(int groupId, int newMemberId);
        Task NotifyGroupMemberLeftAsync(int groupId, int memberId);
    }
}