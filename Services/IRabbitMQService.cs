namespace SimpleDispatch.NotificationService.Services;

public interface IRabbitMQService
{
    Task StartConsumingAsync(CancellationToken cancellationToken);
    Task StopConsumingAsync();
    event Func<string, Task> MessageReceived;
}