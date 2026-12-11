using System.Text;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace BookNest.Api;

public static class RabbitTopology
{
    public const string Exchange = "booknest.events";
    public const string Queue = "booknest.notifications";
    public const string DeadQueue = "booknest.notifications.dead";

    public static ConnectionFactory Factory(IConfiguration config) => new()
    {
        Uri = new Uri(config["RabbitMq:Uri"] ?? "amqp://guest:guest@localhost:5672/"),
        AutomaticRecoveryEnabled = true, DispatchConsumersAsync = true,
        RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
    };

    public static void Declare(IModel channel)
    {
        channel.ExchangeDeclare(Exchange, ExchangeType.Topic, durable: true);
        channel.QueueDeclare(DeadQueue, true, false, false);
        channel.QueueDeclare(Queue, true, false, false, new Dictionary<string, object>
        {
            ["x-dead-letter-exchange"] = "", ["x-dead-letter-routing-key"] = DeadQueue
        });
        channel.QueueBind(Queue, Exchange, "book.borrowed");
        channel.QueueBind(Queue, Exchange, "book.returned");
    }
}

public interface IEventPublisher
{
    void Publish(OutboxEvent item);
}

public sealed class RabbitPublisher : IEventPublisher, IDisposable
{
    private readonly IConnection connection;
    private readonly IModel channel;
    private int returned;

    public RabbitPublisher(IConfiguration config)
    {
        connection = RabbitTopology.Factory(config).CreateConnection();
        channel = connection.CreateModel();
        RabbitTopology.Declare(channel);
        channel.ConfirmSelect();
        channel.BasicReturn += (_, _) => Interlocked.Exchange(ref returned, 1);
    }

    public void Publish(OutboxEvent item)
    {
        Interlocked.Exchange(ref returned, 0);
        var props = channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";
        props.MessageId = item.Id.ToString();
        channel.BasicPublish(RabbitTopology.Exchange, item.Type == "BookBorrowed" ? "book.borrowed" : "book.returned",
            mandatory: true, basicProperties: props, body: Encoding.UTF8.GetBytes(item.Payload));
        channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(8));
        if (Volatile.Read(ref returned) != 0) throw new InvalidOperationException("RabbitMQ returned an unroutable notification.");
    }

    public void Dispose()
    {
        channel.Dispose();
        connection.Dispose();
    }
}

public sealed class OutboxPublisher(IServiceScopeFactory scopes, IConfiguration config, ILogger<OutboxPublisher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<Database>();
                var now = DateTimeOffset.UtcNow;
                var batch = await db.OutboxEvents.Where(x => x.PublishedAt == null && x.NextAttempt <= now)
                    .OrderBy(x => x.CreatedAt).Take(20).ToListAsync(stoppingToken);
                if (batch.Count != 0)
                {
                    RabbitPublisher? publisher = null;
                    try
                    {
                        foreach (var item in batch)
                        {
                            try
                            {
                                publisher ??= new RabbitPublisher(config);
                                publisher.Publish(item);
                                item.PublishedAt = DateTimeOffset.UtcNow;
                                item.LastError = null;
                            }
                            catch (Exception error)
                            {
                                item.RetryCount++;
                                item.LastError = error.GetType().Name;
                                item.NextAttempt = DateTimeOffset.UtcNow.AddSeconds(Math.Min(300, Math.Pow(2, Math.Min(8, item.RetryCount))));
                                await db.SaveChangesAsync(stoppingToken);
                                break;
                            }
                            await db.SaveChangesAsync(stoppingToken);
                        }
                    }
                    finally { publisher?.Dispose(); }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Outbox polling failed with {ErrorType}", error.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }
}
