// Services/Interfaces/IConnectionManager.cs
namespace ChatApi.Services.Interfaces
{
    public interface IConnectionManager
    {
        // Connection management
        Task<bool> AddConnection(int userId, string connectionId);
        Task<bool> RemoveConnection(int userId, string connectionId);
        Task<bool> RemoveConnectionByConnectionId(string connectionId);
        Task<bool> UserHasActiveConnections(int userId);
        
        // Get connections
        Task<List<string>> GetUserConnections(int userId);
        Task<int?> GetUserIdFromConnectionId(string connectionId);
        Task<List<int>> GetAllActiveUserIds();
        Task<Dictionary<int, List<string>>> GetAllConnections();
        Task<int> GetActiveConnectionsCount();
        
        // Group management (for SignalR groups)
        Task<bool> AddUserToGroup(int userId, string groupName);
        Task<bool> RemoveUserFromGroup(int userId, string groupName);
        Task<List<string>> GetUserGroups(int userId);
        Task<List<int>> GetGroupUsers(string groupName);
        
        // Cleanup and maintenance
        Task<int> CleanupInactiveConnectionsAsync(List<string> activeConnectionIds);
        Task<bool> ValidateConnection(int userId, string connectionId);
        
        // Presence tracking
        Task SetUserOnline(int userId, string connectionId);
        Task SetUserOffline(int userId);
        Task<bool> IsUserOnline(int userId);
        Task<bool> IsGroupMutedForUser(int groupId, int userId);
        
        // Statistics
        Task<ConnectionStatistics> GetConnectionStatistics();
    }
    
    public class ConnectionStatistics
    {
        public int TotalActiveConnections { get; set; }
        public int TotalOnlineUsers { get; set; }
        public Dictionary<int, int> UserConnectionCounts { get; set; } = new();
        public DateTime Timestamp { get; set; }
    }
}
