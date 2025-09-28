namespace SimpleDispatch.NotificationService.Services;

public class RabbitMQConsumerService : BackgroundService
{
    private readonly IRabbitMQService _rabbitMQService;
    private readonly IWebSocketManager _webSocketManager;
    private readonly ILogger<RabbitMQConsumerService> _logger;

    public RabbitMQConsumerService(
        IRabbitMQService rabbitMQService,
        IWebSocketManager webSocketManager,
        ILogger<RabbitMQConsumerService> logger)
    {
        _rabbitMQService = rabbitMQService;
        _webSocketManager = webSocketManager;
        _logger = logger;

        // Subscribe to RabbitMQ message received event
        _rabbitMQService.MessageReceived += OnMessageReceived;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RabbitMQ Consumer Service starting");

        try
        {
            await _rabbitMQService.StartConsumingAsync(stoppingToken);
            
            // Keep the service running
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("RabbitMQ Consumer Service stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in RabbitMQ Consumer Service");
        }
        finally
        {
            await _rabbitMQService.StopConsumingAsync();
        }
    }

    private async Task OnMessageReceived(string message)
    {
        try
        {
            _logger.LogInformation($"Forwarding RabbitMQ message to WebSocket clients: {message}");
            
            // Forward the message to all connected WebSocket clients
            await _webSocketManager.SendMessageToAllAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error forwarding RabbitMQ message to WebSocket clients");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("RabbitMQ Consumer Service is stopping");
        
        // Unsubscribe from events
        _rabbitMQService.MessageReceived -= OnMessageReceived;
        
        await _rabbitMQService.StopConsumingAsync();
        await base.StopAsync(cancellationToken);
    }
}