using ChatApi.Services.Interfaces;


namespace ChatApi.Services.BackgroundServices;

public class ConnectionCleanupBackgroundService : BackgroundService
{
    private readonly IConnectionManager _connectionManager;
    private readonly ILogger<ConnectionCleanupBackgroundService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromMinutes(5);
    private readonly TimeSpan _inactivityTimeout = TimeSpan.FromMinutes(10);

    public ConnectionCleanupBackgroundService(
        IConnectionManager connectionManager,
        ILogger<ConnectionCleanupBackgroundService> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Connection cleanup service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Get all connections as Dictionary<int, List<string>>
                var allConnections = await _connectionManager.GetAllConnections();

                // Extract all connection IDs into a single list
                var activeConnectionIds = allConnections
                    .SelectMany(kvp => kvp.Value)
                    .ToList();

                // Clean up inactive connections
                await _connectionManager.CleanupInactiveConnectionsAsync(activeConnectionIds);

                var stats = await _connectionManager.GetConnectionStatistics();
                _logger.LogInformation(
                    "Connection stats - Connected users: {ConnectedUsers}, Active connections: {ActiveConnections}",
                    stats.TotalOnlineUsers,
                    stats.TotalActiveConnections);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during connection cleanup");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }

        _logger.LogInformation("Connection cleanup service stopped");
    }

}
