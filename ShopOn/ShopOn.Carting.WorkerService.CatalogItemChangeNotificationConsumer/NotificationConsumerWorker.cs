using System.Text;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

using ShopOn.Carting.Application.Constants;

namespace ShopOn.Carting.WorkerService.CatalogItemChangeNotificationConsumer;

public class NotificationConsumerWorker : BackgroundService
{
    private readonly ILogger<NotificationConsumerWorker> _logger;
    private readonly ConnectionFactory _connectionFactory;
    private readonly string _queueName;

    public NotificationConsumerWorker(ILogger<NotificationConsumerWorker> logger, IConfiguration configuration)
    {
        _logger = logger;
        var section = configuration.GetSection("RabbitMQ");
        _connectionFactory = new ConnectionFactory { HostName = section["HostName"] ?? "localhost" };
        _queueName = Common.QueueName.CatalogItemChangeNotification;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Must match the declaration used by RabbitMQBus.SendNotificationAsync
        await channel.QueueDeclareAsync(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var message = Encoding.UTF8.GetString(ea.Body.ToArray());
                _logger.LogInformation("Notification received from '{Queue}': {Message}", _queueName, message);

                // Process the notification here (e.g., update the cart based on the catalog item change)
                ProcessNotification(message);

                await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process notification");
                await channel.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(_queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        _logger.LogInformation("Listening on queue '{Queue}'", _queueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void ProcessNotification(string message)
    {
        var parts = message.Split('|');
        var productId = parts[0];
        var newPrice = decimal.Parse(parts[1]);

        // logic to update the cart items based on the catalog item change.

        _logger.LogInformation("Processing notification: {Message}", message);
    }
}