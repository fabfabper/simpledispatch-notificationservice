using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace SimpleDispatch.NotificationService.Services;

public interface IWebSocketManager
{
    Task HandleWebSocketAsync(WebSocket webSocket);
    Task SendMessageToAllAsync(string message);
    Task SendMessageToClientAsync(string connectionId, string message);
}

public class WebSocketManager : IWebSocketManager
{
    private readonly ConcurrentDictionary<string, WebSocket> _connections = new();
    private readonly ILogger<WebSocketManager> _logger;

    public WebSocketManager(ILogger<WebSocketManager> logger)
    {
        _logger = logger;
    }

    public async Task HandleWebSocketAsync(WebSocket webSocket)
    {
        var connectionId = Guid.NewGuid().ToString();
        _connections.TryAdd(connectionId, webSocket);
        _logger.LogInformation($"WebSocket client connected: {connectionId}");

        try
        {
            // Send welcome message
            await SendWelcomeMessage(webSocket, connectionId);

            var buffer = new byte[1024 * 4];
            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    _logger.LogInformation($"Received message from {connectionId}: {message}");
                    
                    // Echo message back to all clients
                    await SendMessageToAllAsync($"Echo from {connectionId}: {message}");
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Connection closed", CancellationToken.None);
                }
            }
        }
        catch (WebSocketException ex)
        {
            _logger.LogError(ex, $"WebSocket error for connection {connectionId}");
        }
        finally
        {
            _connections.TryRemove(connectionId, out _);
            _logger.LogInformation($"WebSocket client disconnected: {connectionId}");
        }
    }

    public async Task SendMessageToAllAsync(string message)
    {
        var messageBytes = Encoding.UTF8.GetBytes(message);
        var tasks = new List<Task>();

        foreach (var connection in _connections.ToList())
        {
            if (connection.Value.State == WebSocketState.Open)
            {
                tasks.Add(SendMessageAsync(connection.Value, messageBytes, connection.Key));
            }
            else
            {
                _connections.TryRemove(connection.Key, out _);
            }
        }

        await Task.WhenAll(tasks);
    }

    public async Task SendMessageToClientAsync(string connectionId, string message)
    {
        if (_connections.TryGetValue(connectionId, out var webSocket) && webSocket.State == WebSocketState.Open)
        {
            var messageBytes = Encoding.UTF8.GetBytes(message);
            await SendMessageAsync(webSocket, messageBytes, connectionId);
        }
    }

    private async Task SendMessageAsync(WebSocket webSocket, byte[] messageBytes, string connectionId)
    {
        try
        {
            await webSocket.SendAsync(
                new ArraySegment<byte>(messageBytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }
        catch (WebSocketException ex)
        {
            _logger.LogError(ex, $"Failed to send message to connection {connectionId}");
            _connections.TryRemove(connectionId, out _);
        }
    }

    private async Task SendWelcomeMessage(WebSocket webSocket, string connectionId)
    {
        var welcomeMessage = JsonSerializer.Serialize(new
        {
            type = "connection",
            connectionId = connectionId,
            message = "Connected to WebSocket server",
            timestamp = DateTime.UtcNow
        });

        var messageBytes = Encoding.UTF8.GetBytes(welcomeMessage);
        await webSocket.SendAsync(
            new ArraySegment<byte>(messageBytes),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None);
    }
}