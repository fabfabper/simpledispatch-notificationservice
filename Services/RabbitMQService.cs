using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace SimpleDispatch.NotificationService.Services;

public class RabbitMQService : IRabbitMQService, IDisposable
{
    private readonly RabbitMQSettings _settings;
    private readonly ILogger<RabbitMQService> _logger;
    private IConnection? _connection;
    private IModel? _channel;
    private EventingBasicConsumer? _consumer;
    private bool _isConsuming = false;

    public event Func<string, Task> MessageReceived = delegate { return Task.CompletedTask; };

    public RabbitMQService(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task StartConsumingAsync(CancellationToken cancellationToken)
    {
        if (_isConsuming)
        {
            _logger.LogWarning("RabbitMQ consumer is already running");
            return;
        }

        try
        {
            await Task.Run(() => InitializeConnection(), cancellationToken);
            _isConsuming = true;
            _logger.LogInformation("RabbitMQ consumer started successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start RabbitMQ consumer");
            throw;
        }
    }

    public async Task StopConsumingAsync()
    {
        if (!_isConsuming)
        {
            return;
        }

        try
        {
            _isConsuming = false;
            
            if (_consumer != null && _channel != null)
            {
                _channel.BasicCancel(_consumer.ConsumerTags.FirstOrDefault() ?? "");
            }

            _channel?.Close();
            _connection?.Close();
            
            _logger.LogInformation("RabbitMQ consumer stopped successfully");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping RabbitMQ consumer");
        }
    }

    private void InitializeConnection()
    {
        var factory = new ConnectionFactory()
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Declare exchange if specified
        if (!string.IsNullOrEmpty(_settings.ExchangeName))
        {
            _channel.ExchangeDeclare(
                exchange: _settings.ExchangeName,
                type: _settings.ExchangeType,
                durable: _settings.ExchangeDurable,
                autoDelete: _settings.ExchangeAutoDelete,
                arguments: null);

            _logger.LogInformation($"Declared exchange '{_settings.ExchangeName}' of type '{_settings.ExchangeType}'");
        }

        // Declare queue
        _channel.QueueDeclare(
            queue: _settings.QueueName,
            durable: _settings.Durable,
            exclusive: _settings.Exclusive,
            autoDelete: _settings.AutoDelete,
            arguments: null);

        // Bind queue to exchange if both are specified
        if (!string.IsNullOrEmpty(_settings.ExchangeName))
        {
            _channel.QueueBind(
                queue: _settings.QueueName,
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey);

            _logger.LogInformation($"Bound queue '{_settings.QueueName}' to exchange '{_settings.ExchangeName}' with routing key '{_settings.RoutingKey}'");
        }

        _consumer = new EventingBasicConsumer(_channel);

        _consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var routingKey = ea.RoutingKey;
                var exchange = ea.Exchange;
                
                _logger.LogInformation($"[x] Received message from RabbitMQ - Exchange: '{exchange}', Routing Key: '{routingKey}', Message: {message}");
                
                // Forward message via WebSocket
                await MessageReceived.Invoke(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing RabbitMQ message");
            }
        };

        _channel.BasicConsume(
            queue: _settings.QueueName,
            autoAck: _settings.AutoAck,
            consumer: _consumer);

        var exchangeInfo = !string.IsNullOrEmpty(_settings.ExchangeName) 
            ? $" bound to exchange '{_settings.ExchangeName}'" 
            : "";
        _logger.LogInformation($" [*] Waiting for messages from queue '{_settings.QueueName}'{exchangeInfo}. To exit press CTRL+C");
    }

    public void Dispose()
    {
        StopConsumingAsync().GetAwaiter().GetResult();
        _channel?.Dispose();
        _connection?.Dispose();
    }
}