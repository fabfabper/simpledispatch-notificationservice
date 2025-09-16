using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace simpledispatch_notificationservice;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly RabbitMQSettings _rabbitSettings;
    private RabbitMQ.Client.IConnection? _connection;
    private RabbitMQ.Client.IModel? _channel;
    private readonly WebSocketManager _wsManager;

    public Worker(ILogger<Worker> logger, IOptions<RabbitMQSettings> rabbitOptions, WebSocketManager wsManager)
    {
        _logger = logger;
        _rabbitSettings = rabbitOptions.Value;
        _wsManager = wsManager;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var factory = new RabbitMQ.Client.ConnectionFactory
        {
            HostName = _rabbitSettings.Host,
            Port = _rabbitSettings.Port,
            UserName = _rabbitSettings.Username,
            Password = _rabbitSettings.Password
        };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_rabbitSettings.Exchange, RabbitMQ.Client.ExchangeType.Topic, durable: true, autoDelete: false);
        return base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queueName = _channel!.QueueDeclare().QueueName;
        _channel.QueueBind(queue: queueName, exchange: _rabbitSettings.Exchange, routingKey: _rabbitSettings.RoutingKeyPattern);

        var consumer = new RabbitMQ.Client.Events.EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            _logger.LogInformation($"Received message: {message} with routing key: {ea.RoutingKey}");
            await _wsManager.BroadcastAsync(message);
        };

        _channel.BasicConsume(queue: queueName, autoAck: true, consumer: consumer);

        // Keep the task alive until cancellation
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
