namespace simpledispatch_notificationservice;

public class RabbitMQSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Exchange { get; set; } = string.Empty;
    public string RoutingKeyPattern { get; set; } = string.Empty;
}
