// Services/Implementations/ConnectionManager.cs
using System.Collections.Concurrent;
using System.Collections.Immutable;
using ChatApi.Services.Interfaces;

namespace ChatApi.Services.Implementations
{
    public class ConnectionManager : IConnectionManager
    {
        // Store user connections (UserId -> List of ConnectionIds)
        private readonly ConcurrentDictionary<int, List<string>> _userConnections;

        // Store connection mapping (ConnectionId -> UserId)
        private readonly ConcurrentDictionary<string, int> _connectionToUser;

        // Store user groups (UserId -> List of GroupNames)
        private readonly ConcurrentDictionary<int, List<string>> _userGroups;

        // Store group members (GroupName -> List of UserIds)
        private readonly ConcurrentDictionary<string, List<int>> _groupUsers;

        // Store online status with last seen timestamp (UserId -> LastSeen)
        private readonly ConcurrentDictionary<int, DateTime> _onlineUsers;

        private readonly ILogger<ConnectionManager> _logger;
        private readonly ICacheService _cacheService;
        private readonly SemaphoreSlim _cleanupLock = new SemaphoreSlim(1, 1);

        public ConnectionManager(ILogger<ConnectionManager> logger, ICacheService cacheService)
        {
            _userConnections = new ConcurrentDictionary<int, List<string>>();
            _connectionToUser = new ConcurrentDictionary<string, int>();
            _userGroups = new ConcurrentDictionary<int, List<string>>();
            _groupUsers = new ConcurrentDictionary<string, List<int>>();
            _onlineUsers = new ConcurrentDictionary<int, DateTime>();
            _logger = logger;
            _cacheService = cacheService;
        }

        // Add a new connection for a user
        public async Task<bool> AddConnection(int userId, string connectionId)
        {
            try
            {
                _logger.LogInformation("=== Adding Connection ===");
                _logger.LogInformation("UserId: {UserId}", userId);
                _logger.LogInformation("ConnectionId: {ConnectionId}", connectionId);

                _connectionToUser[connectionId] = userId;

                var connections = _userConnections.GetOrAdd(userId, new List<string>());
                lock (connections)
                {
                    if (!connections.Contains(connectionId))
                    {
                        connections.Add(connectionId);
                        _logger.LogInformation("Connection added. Total connections for user {UserId}: {Count}", userId, connections.Count);
                    }
                }

                await SetUserOnline(userId, connectionId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding connection for user {UserId}", userId);
                return false;
            }
        }
        // Remove a specific connection
        public async Task<bool> RemoveConnection(int userId, string connectionId)
        {
            try
            {
                // Remove from connection mapping
                _connectionToUser.TryRemove(connectionId, out _);

                // Remove from user's connections
                if (_userConnections.TryGetValue(userId, out var connections))
                {
                    lock (connections)
                    {
                        connections.Remove(connectionId);

                        // If no more connections, remove user from online and cleanup
                        if (connections.Count == 0)
                        {
                            _userConnections.TryRemove(userId, out _);
                            SetUserOffline(userId);
                        }
                    }
                }

                _logger.LogDebug("Removed connection {ConnectionId} for user {UserId}", connectionId, userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing connection {ConnectionId} for user {UserId}", connectionId, userId);
                return false;
            }
        }

        // Remove connection by connection ID only
        public async Task<bool> RemoveConnectionByConnectionId(string connectionId)
        {
            if (_connectionToUser.TryGetValue(connectionId, out int userId))
            {
                return await RemoveConnection(userId, connectionId);
            }
            return false;
        }

        // Check if user has any active connections
        public Task<bool> UserHasActiveConnections(int userId)
        {
            return Task.FromResult(_userConnections.ContainsKey(userId) && _userConnections[userId].Count > 0);
        }

        // Get all connections for a user
        public Task<List<string>> GetUserConnections(int userId)
        {
            if (_userConnections.TryGetValue(userId, out var connections))
            {
                lock (connections)
                {
                    return Task.FromResult(connections.ToList());
                }
            }
            return Task.FromResult(new List<string>());
        }

        // Get user ID from connection ID
        public Task<int?> GetUserIdFromConnectionId(string connectionId)
        {
            if (_connectionToUser.TryGetValue(connectionId, out int userId))
            {
                return Task.FromResult<int?>(userId);
            }
            return Task.FromResult<int?>(null);
        }

        // Get all active user IDs
        public Task<List<int>> GetAllActiveUserIds()
        {
            return Task.FromResult(_userConnections.Keys.ToList());
        }

        // Get total active connections count
        public Task<int> GetActiveConnectionsCount()
        {
            return Task.FromResult(_connectionToUser.Count);
        }

        // Add user to a SignalR group
        public async Task<bool> AddUserToGroup(int userId, string groupName)
        {
            try
            {
                // Add to user's groups
                var groups = _userGroups.GetOrAdd(userId, []);
                lock (groups)
                {
                    if (!groups.Contains(groupName))
                    {
                        groups.Add(groupName);
                    }
                }

                // Add to group users
                var users = _groupUsers.GetOrAdd(groupName, []);
                lock (users)
                {
                    if (!users.Contains(userId))
                    {
                        users.Add(userId);
                    }
                }

                _logger.LogDebug("Added user {UserId} to group {GroupName}", userId, groupName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding user {UserId} to group {GroupName}", userId, groupName);
                return false;
            }
        }

        // Remove user from a SignalR group
        public async Task<bool> RemoveUserFromGroup(int userId, string groupName)
        {
            try
            {
                // Remove from user's groups
                if (_userGroups.TryGetValue(userId, out var groups))
                {
                    lock (groups)
                    {
                        groups.Remove(groupName);
                        if (groups.Count == 0)
                        {
                            _userGroups.TryRemove(userId, out _);
                        }
                    }
                }

                // Remove from group users
                if (_groupUsers.TryGetValue(groupName, out var users))
                {
                    lock (users)
                    {
                        users.Remove(userId);
                        if (users.Count == 0)
                        {
                            _groupUsers.TryRemove(groupName, out _);
                        }
                    }
                }

                _logger.LogDebug("Removed user {UserId} from group {GroupName}", userId, groupName);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing user {UserId} from group {GroupName}", userId, groupName);
                return false;
            }
        }

        // Get all groups a user belongs to
        public Task<List<string>> GetUserGroups(int userId)
        {
            if (_userGroups.TryGetValue(userId, out var groups))
            {
                lock (groups)
                {
                    return Task.FromResult(groups.ToList());
                }
            }
            return Task.FromResult(new List<string>());
        }

        // Get all users in a group
        public Task<List<int>> GetGroupUsers(string groupName)
        {
            if (_groupUsers.TryGetValue(groupName, out var users))
            {
                lock (users)
                {
                    return Task.FromResult(users.ToList());
                }
            }
            return Task.FromResult(new List<int>());
        }

        // Clean up inactive connections
        public async Task<int> CleanupInactiveConnectionsAsync(List<string> activeConnectionIds)
        {
            await _cleanupLock.WaitAsync();
            try
            {
                var removedCount = 0;
                var activeSet = new HashSet<string>(activeConnectionIds);

                // Find connections that are no longer active
                var inactiveConnections = _connectionToUser.Keys
                    .Where(connId => !activeSet.Contains(connId))
                    .ToList();

                foreach (var connectionId in inactiveConnections)
                {
                    if (_connectionToUser.TryGetValue(connectionId, out int userId))
                    {
                        await RemoveConnection(userId, connectionId);
                        removedCount++;
                    }
                }

                if (removedCount > 0)
                {
                    _logger.LogInformation("Cleaned up {Count} inactive connections", removedCount);
                }

                return removedCount;
            }
            finally
            {
                _cleanupLock.Release();
            }
        }

        // Validate if a connection exists and belongs to the user
        public Task<bool> ValidateConnection(int userId, string connectionId)
        {
            if (_connectionToUser.TryGetValue(connectionId, out int connectedUserId))
            {
                return Task.FromResult(connectedUserId == userId);
            }
            return Task.FromResult(false);
        }

        // Set user online status
        public Task SetUserOnline(int userId, string connectionId)
        {
            _onlineUsers[userId] = DateTime.UtcNow;
            _logger.LogDebug("User {UserId} is now online", userId);
            return Task.CompletedTask;
        }

        // Set user offline status
        public Task SetUserOffline(int userId)
        {
            _onlineUsers.TryRemove(userId, out _);
            _logger.LogDebug("User {UserId} is now offline", userId);
            return Task.CompletedTask;
        }

        // Check if user is online
        public Task<bool> IsUserOnline(int userId)
        {
            return Task.FromResult(_onlineUsers.ContainsKey(userId));
        }

        public async Task<bool> IsGroupMutedForUser(int groupId, int userId)
        {
            var muteKey = $"group_muted_{userId}_{groupId}";
            return await _cacheService.ExistsAsync(muteKey);
        }

        // Get connection statistics
        public Task<ConnectionStatistics> GetConnectionStatistics()
        {
            var stats = new ConnectionStatistics
            {
                TotalActiveConnections = _connectionToUser.Count,
                TotalOnlineUsers = _onlineUsers.Count,
                UserConnectionCounts = _userConnections.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value.Count
                ),
                Timestamp = DateTime.UtcNow
            };

            return Task.FromResult(stats);
        }

        // Additional utility method to get all connections (useful for broadcasting)
        public async Task<Dictionary<int, List<string>>> GetAllConnections()
        {
            return _userConnections.ToDictionary(x => x.Key, x => x.Value.ToList());
        }


        // Method to get users with multiple connections
        public async Task<Dictionary<int, int>> GetUsersWithMultipleConnections()
        {
            return await Task.FromResult(_userConnections
                .Where(kvp => kvp.Value.Count > 1)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Count));
        }

        // Dispose method for cleanup if needed
        public void Dispose()
        {
            _cleanupLock?.Dispose();
            _userConnections.Clear();
            _connectionToUser.Clear();
            _userGroups.Clear();
            _groupUsers.Clear();
            _onlineUsers.Clear();
        }
    }
}
