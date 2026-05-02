// Services/Implementations/NotificationService.cs
using System.Text.Json;
using ChatApi.Data;
using ChatApi.Models.DTOs;
using ChatApi.Services.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ChatApi.Hubs;

namespace ChatApi.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly IConnectionManager _connectionManager;
        private readonly ICacheService _cacheService;
        private readonly ILogger<NotificationService> _logger;
        private readonly ApplicationDbContext _context;

        public NotificationService(
            IHubContext<ChatHub> hubContext,
            IConnectionManager connectionManager,
            ICacheService cacheService,
            ILogger<NotificationService> logger,
            ApplicationDbContext context)
        {
            _hubContext = hubContext;
            _connectionManager = connectionManager;
            _cacheService = cacheService;
            _logger = logger;
            _context = context;
        }

        public async Task SendUserNotificationAsync(int userId, NotificationDto notification)
        {
            try
            {
                var connections = await _connectionManager.GetUserConnections(userId);
                
                foreach (var connectionId in connections)
                {
                    await _hubContext.Clients.Client(connectionId).SendAsync("ReceiveNotification", notification);
                }
                
                _logger.LogDebug("Notification sent to user {UserId}: {Title}", userId, notification.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to user {UserId}", userId);
            }
        }

        public async Task SendGroupNotificationAsync(int groupId, NotificationDto notification)
        {
            try
            {
                var groupName = $"group_{groupId}";
                await _hubContext.Clients.Group(groupName).SendAsync("ReceiveNotification", notification);
                
                _logger.LogDebug("Notification sent to group {GroupId}: {Title}", groupId, notification.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to group {GroupId}", groupId);
            }
        }

        public async Task BroadcastSystemNotificationAsync(NotificationDto notification)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("ReceiveSystemNotification", notification);
                _logger.LogInformation("System notification broadcasted: {Title}", notification.Title);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error broadcasting system notification");
            }
        }

        public async Task<List<NotificationDto>> GetUserNotificationsAsync(int userId, int page = 1, int pageSize = 50, bool unreadOnly = false)
        {
            try
            {
                var cacheKey = $"user_notifications_{userId}_{page}_{unreadOnly}";
                var cachedNotifications = await _cacheService.GetAsync<List<NotificationDto>>(cacheKey);
                
                if (cachedNotifications != null)
                    return cachedNotifications;

                // In a real implementation, you'd fetch from database
                // For now, return empty list
                var notifications = new List<NotificationDto>();
                
                await _cacheService.SetAsync(cacheKey, notifications, TimeSpan.FromMinutes(5));
                
                return notifications;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting notifications for user {UserId}", userId);
                return new List<NotificationDto>();
            }
        }

        public async Task<int> GetUnreadNotificationCountAsync(int userId)
        {
            try
            {
                var cacheKey = $"unread_notification_count_{userId}";
                var cachedCount = await _cacheService.GetAsync<int>(cacheKey);
                
                if (cachedCount != 0)
                    return cachedCount;

                // In a real implementation, query database for unread count
                var unreadCount = 0;
                
                await _cacheService.SetAsync(cacheKey, unreadCount, TimeSpan.FromMinutes(2));
                
                return unreadCount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread notification count for user {UserId}", userId);
                return 0;
            }
        }

        public async Task<bool> MarkNotificationAsReadAsync(int notificationId, int userId)
        {
            try
            {
                // In a real implementation, update database
                await _cacheService.RemoveAsync($"user_notifications_{userId}_*");
                await _cacheService.RemoveAsync($"unread_notification_count_{userId}");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notification {NotificationId} as read", notificationId);
                return false;
            }
        }

        public async Task<bool> MarkAllNotificationsAsReadAsync(int userId)
        {
            try
            {
                // In a real implementation, update database
                await _cacheService.RemoveAsync($"user_notifications_{userId}_*");
                await _cacheService.RemoveAsync($"unread_notification_count_{userId}");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all notifications as read for user {UserId}", userId);
                return false;
            }
        }

        public async Task<bool> DeleteNotificationAsync(int notificationId, int userId)
        {
            try
            {
                // In a real implementation, soft delete from database
                await _cacheService.RemoveAsync($"user_notifications_{userId}_*");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting notification {NotificationId}", notificationId);
                return false;
            }
        }

        public async Task<bool> ClearAllNotificationsAsync(int userId)
        {
            try
            {
                // In a real implementation, clear all notifications for user
                await _cacheService.RemoveAsync($"user_notifications_{userId}_*");
                await _cacheService.RemoveAsync($"unread_notification_count_{userId}");
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing all notifications for user {UserId}", userId);
                return false;
            }
        }

        public async Task<NotificationPreferencesDto> GetUserNotificationPreferencesAsync(int userId)
        {
            try
            {
                var cacheKey = $"notification_preferences_{userId}";
                var preferences = await _cacheService.GetAsync<NotificationPreferencesDto>(cacheKey);
                
                if (preferences != null)
                    return preferences;

                // Default preferences
                preferences = new NotificationPreferencesDto();
                
                await _cacheService.SetAsync(cacheKey, preferences, TimeSpan.FromDays(7));
                
                return preferences;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting notification preferences for user {UserId}", userId);
                return new NotificationPreferencesDto();
            }
        }

        public async Task<bool> UpdateNotificationPreferencesAsync(int userId, UpdateNotificationPreferencesDto preferencesDto)
        {
            try
            {
                var cacheKey = $"notification_preferences_{userId}";
                var preferences = new NotificationPreferencesDto
                {
                    EnablePushNotifications = preferencesDto.EnablePushNotifications ?? true,
                    EnableEmailNotifications = preferencesDto.EnableEmailNotifications ?? false,
                    EnableSoundForMessages = preferencesDto.EnableSoundForMessages ?? true,
                    DisableForMutedChats = preferencesDto.DisableForMutedChats ?? true,
                    NotificationFilters = preferencesDto.NotificationFilters ?? new Dictionary<NotificationType, bool>()
                };
                
                await _cacheService.SetAsync(cacheKey, preferences, TimeSpan.FromDays(7));
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating notification preferences for user {UserId}", userId);
                return false;
            }
        }

        public async Task NotifyNewMessageAsync(MessageDto message, List<int> recipientIds)
        {
            try
            {
                var notification = new NotificationDto
                {
                    Id = Guid.NewGuid().GetHashCode(),
                    Type = NotificationType.Message,
                    Title = "New Message",
                    Message = $"New message from {message.Sender?.Username}",
                    Data = new Dictionary<string, object>
                    {
                        { "messageId", message.Id },
                        { "chatId", message.ChatId },
                        { "senderId", message.SenderId },
                        { "message", message.Content }
                    },
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };

                foreach (var userId in recipientIds)
                {
                    await SendUserNotificationAsync(userId, notification);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending new message notification");
            }
        }

        public async Task NotifyTypingAsync(int chatId, int userId, bool isTyping)
        {
            try
            {
                var chat = await _context.Chats
                    .Include(c => c.Participants)
                    .FirstOrDefaultAsync(c => c.Id == chatId);

                if (chat == null)
                    return;

                var recipientIds = chat.Participants
                    .Where(p => p.UserId != userId)
                    .Select(p => p.UserId)
                    .ToList();

                foreach (var recipientId in recipientIds)
                {
                    var connections = await _connectionManager.GetUserConnections(recipientId);
                    foreach (var connectionId in connections)
                    {
                        await _hubContext.Clients.Client(connectionId).SendAsync("UserTyping", new
                        {
                            chatId,
                            userId,
                            isTyping,
                            username = (await _context.Users.FindAsync(userId))?.Username
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending typing notification");
            }
        }

        public async Task NotifyUserOnlineAsync(int userId)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("UserOnline", new { userId, timestamp = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending user online notification");
            }
        }

        public async Task NotifyUserOfflineAsync(int userId)
        {
            try
            {
                await _hubContext.Clients.All.SendAsync("UserOffline", new { userId, timestamp = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending user offline notification");
            }
        }

        public async Task NotifyGroupMemberJoinedAsync(int groupId, int newMemberId)
        {
            try
            {
                var group = await _context.GroupChats.FindAsync(groupId);
                var member = await _context.Users.FindAsync(newMemberId);
                
                if (group == null || member == null)
                    return;

                var notification = new NotificationDto
                {
                    Id = Guid.NewGuid().GetHashCode(),
                    Type = NotificationType.GroupInvite,
                    Title = "New Member Joined",
                    Message = $"{member.Username} joined the group {group.Name}",
                    Data = new Dictionary<string, object>
                    {
                        { "groupId", groupId },
                        { "newMemberId", newMemberId },
                        { "groupName", group.Name }
                    },
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };

                await SendGroupNotificationAsync(groupId, notification);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error notifying group member joined");
            }
        }

        public async Task NotifyGroupMemberLeftAsync(int groupId, int memberId)
        {
            try
            {
                var group = await _context.GroupChats.FindAsync(groupId);
                var member = await _context.Users.FindAsync(memberId);
                
                if (group == null || member == null)
                    return;

                var notification = new NotificationDto
                {
                    Id = Guid.NewGuid().GetHashCode(),
                    Type = NotificationType.Info,
                    Title = "Member Left",
                    Message = $"{member.Username} left the group",
                    Data = new Dictionary<string, object>
                    {
                        { "groupId", groupId },
                        { "memberId", memberId }
                    },
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };

                await SendGroupNotificationAsync(groupId, notification);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error notifying group member left");
            }
        }
    }
}
