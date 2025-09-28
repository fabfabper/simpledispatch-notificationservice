namespace SimpleDispatch.NotificationService.Services;

public class RabbitMQSettings
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string QueueName { get; set; } = "orderQueue";
    public string ExchangeName { get; set; } = "";
    public string ExchangeType { get; set; } = "direct";
    public string RoutingKey { get; set; } = "";
    public bool Durable { get; set; } = false;
    public bool Exclusive { get; set; } = false;
    public bool AutoDelete { get; set; } = false;
    public bool AutoAck { get; set; } = true;
    public bool ExchangeDurable { get; set; } = true;
    public bool ExchangeAutoDelete { get; set; } = false;
}