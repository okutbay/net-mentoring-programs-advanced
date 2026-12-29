using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using ShopOn.Library.Messaging.Interfaces;
using System.Text;

namespace ShopOn.Library.Messaging;

public class RabbitMQBus : IBus
{
    private readonly ConnectionFactory _connectionFactory;

    public RabbitMQBus(IConfiguration configuration)
    {
        var rabbitMqConfig = configuration.GetSection("RabbitMQ");
        _connectionFactory = new ConnectionFactory
        {
            HostName = rabbitMqConfig["HostName"]
        };
    }

    public async Task SendNotificationAsync(string message, string queueName, CancellationToken token = default)
    {
        await using var connection = await _connectionFactory.CreateConnectionAsync(cancellationToken: token);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: token);

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: token);

        var body = Encoding.UTF8.GetBytes(message);

        var properties = new BasicProperties
        {
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: queueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: token);
    }
}