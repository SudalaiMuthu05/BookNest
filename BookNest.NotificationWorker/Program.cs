using System.Text.Json;
using BookNest.Api;
using BookNest.Contracts;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Twilio.Clients;
using Twilio.Exceptions;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDbContext<Database>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("BookNest")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=BookNestDB;Trusted_Connection=True;TrustServerCertificate=True"));
builder.Services.AddSingleton<ISmsService, TwilioSmsService>();
builder.Services.AddSingleton<IEmailService, SmtpEmailService>();
builder.Services.AddHostedService<NotificationWorker>();
await builder.Build().RunAsync();

public interface ISmsService
{
    Task<(string Status, string? Sid)> Send(string? phone, string message);
}

public sealed class TwilioSmsService(IConfiguration config, IHostEnvironment env) : ISmsService
{
    public async Task<(string Status, string? Sid)> Send(string? phone, string message)
    {
        if (env.IsDevelopment() && config.GetValue("Twilio:Simulate", true)) return ("Simulated", null);
        if (string.IsNullOrWhiteSpace(phone)) return ("Missing recipient", null);
        var account = Required("AccountSid");
        var sender = config["Twilio:From"];
        var service = config["Twilio:MessagingServiceSid"];
        if (string.IsNullOrWhiteSpace(sender) && string.IsNullOrWhiteSpace(service))
            throw new InvalidOperationException("Configure a Twilio sender.");
        var client = new TwilioRestClient(account, Required("AuthToken"));
        var options = new CreateMessageOptions(new PhoneNumber(phone)) { Body = message };
        if (!string.IsNullOrWhiteSpace(service)) options.MessagingServiceSid = service;
        else options.From = new PhoneNumber(sender!);
        var result = await MessageResource.CreateAsync(options, client);
        return ("Accepted by Twilio", result.Sid);
    }

    private string Required(string key) => config[$"Twilio:{key}"] is { Length: > 0 } value ? value
        : throw new InvalidOperationException($"Configure Twilio:{key}.");
}

public sealed class NotificationWorker(IServiceScopeFactory scopes, IConfiguration config,
    ISmsService sms, IEmailService email, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!config.GetValue<bool>("RabbitMq:Enabled"))
        {
            await PollSqlOutboxAsync(stoppingToken);
            return;
        }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var connection = RabbitTopology.Factory(config).CreateConnection();
                using var channel = connection.CreateModel();
                RabbitTopology.Declare(channel);
                channel.BasicQos(0, 1, false);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.Received += async (_, delivery) =>
                {
                    bool acknowledged;
                    try
                    {
                        var message = JsonSerializer.Deserialize<LibraryEvent>(delivery.Body.Span);
                        acknowledged = message is not null && await Process(message, stoppingToken);
                    }
                    catch (JsonException)
                    {
                        channel.BasicReject(delivery.DeliveryTag, requeue: false);
                        return;
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogWarning("Notification processing failed with {ErrorType}", error.GetType().Name);
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                        channel.BasicNack(delivery.DeliveryTag, multiple: false, requeue: true);
                        return;
                    }
                    if (acknowledged) channel.BasicAck(delivery.DeliveryTag, multiple: false);
                    else channel.BasicReject(delivery.DeliveryTag, requeue: false);
                };
                channel.BasicConsume(RabbitTopology.Queue, autoAck: false, consumer: consumer);
                while (connection.IsOpen && channel.IsOpen) await Task.Delay(2000, stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("RabbitMQ connection unavailable ({ErrorType}). Retrying.", error.GetType().Name);
            }
            await Task.Delay(3000, stoppingToken);
        }
    }

    private async Task PollSqlOutboxAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("NotificationWorker running in direct SQL outbox mode (RabbitMQ disabled).");
        while (!stoppingToken.IsCancellationRequested)
        {
            var count = 0;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<Database>();
                var now = DateTimeOffset.UtcNow;
                var batch = await db.OutboxEvents
                    .Where(x => x.PublishedAt == null && x.NextAttempt <= now)
                    .OrderBy(x => x.CreatedAt)
                    .Take(20)
                    .ToListAsync(stoppingToken);
                count = batch.Count;
                foreach (var item in batch)
                {
                    LibraryEvent? message;
                    try { message = JsonSerializer.Deserialize<LibraryEvent>(item.Payload); }
                    catch (JsonException)
                    {
                        item.PublishedAt = DateTimeOffset.UtcNow;
                        item.LastError = "InvalidPayload";
                        await db.SaveChangesAsync(stoppingToken);
                        continue;
                    }
                    if (message is null)
                    {
                        item.PublishedAt = DateTimeOffset.UtcNow;
                        item.LastError = "EmptyPayload";
                        await db.SaveChangesAsync(stoppingToken);
                        continue;
                    }
                    try
                    {
                        var acknowledged = await Process(message, stoppingToken);
                        item.PublishedAt = DateTimeOffset.UtcNow;
                        item.LastError = acknowledged ? null : "Dead letter";
                    }
                    catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogWarning("Notification processing failed with {ErrorType}", error.GetType().Name);
                        item.RetryCount++;
                        item.LastError = error.GetType().Name;
                        item.NextAttempt = DateTimeOffset.UtcNow.AddSeconds(Math.Min(300, Math.Pow(2, Math.Min(8, item.RetryCount))));
                    }
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("SQL outbox polling failed ({ErrorType}). Retrying.", error.GetType().Name);
            }
            if (count < 20) await Task.Delay(3000, stoppingToken);
        }
    }

    private async Task<bool> Process(LibraryEvent message, CancellationToken ct)
    {
        if (message.EventType is not ("BookBorrowed" or "BookReturned")) return false;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<Database>();
        // A SQL session lock serializes delivery of each event across worker instances.
        await db.Database.OpenConnectionAsync(ct);
        var resource = $"BookNestSMS:{message.EventId}";
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "DECLARE @result int; EXEC @result = sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 10000; SELECT @result;";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@resource";
        parameter.Value = resource;
        command.Parameters.Add(parameter);
        if ((int)(await command.ExecuteScalarAsync(ct))! < 0) throw new InvalidOperationException("Could not acquire the notification lock.");
        try
        {
            var row = await db.NotificationLogs.FindAsync([message.EventId], ct);
            var smsDone = row?.Status is "Simulated" or "Accepted by Twilio" or "Missing recipient";
            var emailDone = row?.EmailStatus is "Sent" or "Missing email";
            if (smsDone && emailDone) return true;
            if (row?.Status == "Dead letter" && emailDone) return false;
            var member = await db.Profile(message.UserId, ct);
            if (row is null)
            {
                row = new NotificationLog { EventId = message.EventId, TransactionId = message.TransactionId,
                    UserId = message.UserId, Type = message.EventType,
                    RecipientSuffix = member.Phone is { Length: >= 4 } phone ? phone[^4..] : null };
                db.Add(row);
            }
            row.Attempts++;
            await db.SaveChangesAsync(ct);

            if (!emailDone)
            {
                var (subject, emailBody) = message.EventType == "BookBorrowed"
                    ? ($"BookNest Borrowing Confirmation - {message.BookTitle}", $"""
                        Dear {member.Name},

                        Your book borrowing has been approved.

                        Book: {message.BookTitle}
                        Borrow Date: {message.BorrowDate:dd MMM yyyy}
                        Due Date: {message.DueDate:dd MMM yyyy}

                        Please return the book on or before the due date.

                        Thank you,
                        BookNest Library
                        """)
                    : ($"BookNest Return Confirmation - {message.BookTitle}", $"""
                        Dear {member.Name},

                        Your book return has been confirmed.

                        Book: {message.BookTitle}
                        Return Status: {message.Classification}
                        Overdue Days: {message.OverdueDays}
                        Fine Assessed: Rs. {message.FineAmount:0.00}
                        Loyalty Reward Credited: Rs. {message.LoyaltyCredit:0.00}
                        Wallet Balance: Rs. {message.WalletBalance:0.00}

                        Thank you,
                        BookNest Library
                        """);
                try
                {
                    var emailStatus = await email.Send(member.Email, subject, emailBody, ct);
                    row.EmailStatus = emailStatus;
                    row.EmailSentAt = emailStatus == "Sent" ? DateTimeOffset.UtcNow : null;
                }
                catch (Exception error) when (!ct.IsCancellationRequested)
                {
                    logger.LogWarning("Email delivery failed with {ErrorType}", error.GetType().Name);
                    row.EmailStatus = "Failed";
                    row.Error = error.GetType().Name;
                }
                await db.SaveChangesAsync(ct);
            }

            if (smsDone) return true;
            if (row.Status == "Dead letter") return false;

            var body = message.EventType == "BookBorrowed"
                ? $"Dear {member.Name}, you borrowed \"{message.BookTitle}\" on {message.BorrowDate:dd MMM yyyy}. Due {message.DueDate:dd MMM yyyy}. Please return it on time. — BookNest Library"
                : $"Dear {member.Name}, \"{message.BookTitle}\" was returned. Status: {message.Classification}. Overdue days: {message.OverdueDays}. Fine: Rs. {message.FineAmount:0.00}. Reward: Rs. {message.LoyaltyCredit:0.00}. Wallet: Rs. {message.WalletBalance:0.00}. — BookNest Library";
            try
            {
                var result = await sms.Send(member.Phone, body);
                row.Status = result.Status;
                row.ProviderId = result.Sid;
                row.SentAt = result.Status == "Missing recipient" ? null : DateTimeOffset.UtcNow;
                row.Error = null;
                await db.SaveChangesAsync(ct);
                return true;
            }
            catch (Exception error) when (!ct.IsCancellationRequested)
            {
                var transient = error is ApiException { Status: 429 or >= 500 } or HttpRequestException or TimeoutException or TaskCanceledException;
                row.Error = error.GetType().Name;
                row.Status = transient && row.Attempts < 4 ? "Retrying" : "Dead letter";
                await db.SaveChangesAsync(ct);
                if (row.Status == "Dead letter") return false;
                throw;
            }
        }
        finally
        {
            command.CommandText = "EXEC sp_releaseapplock @Resource = @resource, @LockOwner = 'Session';";
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }
}
