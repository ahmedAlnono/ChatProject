namespace ChatApi.Models.DTOs
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public NotificationType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, object>? Data { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
    }

    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Error,
        Message,
        Mention,
        GroupInvite,
        FriendRequest,
        System
    }

    public class NotificationPreferencesDto
    {
        public bool EnablePushNotifications { get; set; } = true;
        public bool EnableEmailNotifications { get; set; } = false;
        public bool EnableSoundForMessages { get; set; } = true;
        public bool DisableForMutedChats { get; set; } = true;
        public Dictionary<NotificationType, bool> NotificationFilters { get; set; } = [];
    }

    public class UpdateNotificationPreferencesDto
    {
        public bool? EnablePushNotifications { get; set; }
        public bool? EnableEmailNotifications { get; set; }
        public bool? EnableSoundForMessages { get; set; }
        public bool? DisableForMutedChats { get; set; }
        public Dictionary<NotificationType, bool>? NotificationFilters { get; set; }
    }
}

