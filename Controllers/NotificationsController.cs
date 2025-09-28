using Microsoft.AspNetCore.Mvc;
using SimpleDispatch.NotificationService.Services;

namespace SimpleDispatch.NotificationService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly IWebSocketManager _webSocketManager;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        IWebSocketManager webSocketManager,
        ILogger<NotificationsController> logger)
    {
        _webSocketManager = webSocketManager;
        _logger = logger;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendNotification([FromBody] NotificationRequest request)
    {
        try
        {
            await _webSocketManager.SendMessageToAllAsync(request.Message);
            _logger.LogInformation($"Notification sent: {request.Message}");
            return Ok(new { success = true, message = "Notification sent successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send notification");
            return StatusCode(500, new { success = false, message = "Failed to send notification" });
        }
    }

    [HttpPost("send/{connectionId}")]
    public async Task<IActionResult> SendNotificationToClient(string connectionId, [FromBody] NotificationRequest request)
    {
        try
        {
            await _webSocketManager.SendMessageToClientAsync(connectionId, request.Message);
            _logger.LogInformation($"Notification sent to {connectionId}: {request.Message}");
            return Ok(new { success = true, message = "Notification sent successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to send notification to {connectionId}");
            return StatusCode(500, new { success = false, message = "Failed to send notification" });
        }
    }

    [HttpGet("rabbitmq/test")]
    public IActionResult TestRabbitMQ()
    {
        return Ok(new
        {
            message = "RabbitMQ Integration Status",
            endpoints = new
            {
                webSocket = "ws://localhost:5000/ws",
                testClient = "http://localhost:5000/index.html"
            },
            instructions = new[]
            {
                "1. Make sure RabbitMQ server is running on localhost:5672",
                "2. Open the test client at http://localhost:5000/index.html",
                "3. Connect to WebSocket by clicking 'Connect'",
                "4. Send messages to the 'orderQueue' queue in RabbitMQ (via RabbitMQ Management UI or external publisher)",
                "5. Messages will be automatically consumed and forwarded to WebSocket clients",
                "6. You'll see messages appear in the WebSocket test client with [RabbitMQ] prefix"
            },
            rabbitMqQueue = "orderQueue",
            note = "This service only consumes messages from RabbitMQ. Use RabbitMQ Management UI or external tools to publish messages."
        });
    }
}

public class NotificationRequest
{
    public string Message { get; set; } = string.Empty;
}