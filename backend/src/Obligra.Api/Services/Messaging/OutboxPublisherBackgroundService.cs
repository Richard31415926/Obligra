using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Messaging;

public sealed class OutboxPublisherBackgroundService(
    IServiceScopeFactory scopeFactory,
    IMessageBusPublisher publisher,
    IOptions<MessagingOptions> options,
    ILogger<OutboxPublisherBackgroundService> logger) : BackgroundService
{
    private readonly MessagingOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Outbox publisher is disabled.");
            return;
        }

        logger.LogInformation(
            "Outbox publisher started with {Transport} transport and batch size {BatchSize}",
            _options.Transport,
            _options.BatchSize);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.PollIntervalSeconds)));

        do
        {
            try
            {
                var claimed = await ClaimBatchAsync(stoppingToken);
                foreach (var message in claimed)
                {
                    await PublishOneAsync(message, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox publishing iteration failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<IReadOnlyCollection<OutboxMessage>> ClaimBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObligraDbContext>();
        var now = DateTimeOffset.UtcNow;
        var lockId = Guid.NewGuid();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        List<OutboxMessage> messages;
        if (dbContext.Database.IsNpgsql())
        {
            messages = await dbContext.OutboxMessages
                .FromSqlInterpolated($$"""
                    SELECT * FROM "OutboxMessages"
                    WHERE (
                        "Status" IN ({{(int)OutboxMessageStatus.Pending}}, {{(int)OutboxMessageStatus.Failed}})
                        OR ("Status" = {{(int)OutboxMessageStatus.Processing}} AND "LockedUntil" < {{now}})
                    )
                    AND "NextAttemptAt" <= {{now}}
                    ORDER BY "OccurredAt"
                    FOR UPDATE SKIP LOCKED
                    LIMIT {{_options.BatchSize}}
                    """)
                .ToListAsync(cancellationToken);
        }
        else
        {
            messages = await dbContext.OutboxMessages
                .Where(x =>
                    (x.Status == OutboxMessageStatus.Pending || x.Status == OutboxMessageStatus.Failed ||
                     (x.Status == OutboxMessageStatus.Processing && x.LockedUntil < now)) &&
                    x.NextAttemptAt <= now)
                .OrderBy(x => x.OccurredAt)
                .Take(_options.BatchSize)
                .ToListAsync(cancellationToken);
        }

        foreach (var message in messages)
        {
            message.Status = OutboxMessageStatus.Processing;
            message.LockId = lockId;
            message.LockedUntil = now.AddSeconds(Math.Max(10, _options.LockSeconds));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return messages;
    }

    private async Task PublishOneAsync(OutboxMessage claimed, CancellationToken cancellationToken)
    {
        try
        {
            await publisher.PublishAsync(claimed, cancellationToken);
            await CompleteAsync(claimed, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await FailAsync(claimed, exception, cancellationToken);
        }
    }

    private async Task CompleteAsync(OutboxMessage claimed, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObligraDbContext>();
        var message = await dbContext.OutboxMessages
            .SingleAsync(x => x.Id == claimed.Id && x.LockId == claimed.LockId, cancellationToken);

        message.Status = OutboxMessageStatus.Published;
        message.PublishedAt = DateTimeOffset.UtcNow;
        message.LockId = null;
        message.LockedUntil = null;
        message.LastError = null;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task FailAsync(
        OutboxMessage claimed,
        Exception exception,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObligraDbContext>();
        var message = await dbContext.OutboxMessages
            .SingleAsync(x => x.Id == claimed.Id && x.LockId == claimed.LockId, cancellationToken);

        message.AttemptCount++;
        message.Status = message.AttemptCount >= _options.MaxAttempts
            ? OutboxMessageStatus.DeadLettered
            : OutboxMessageStatus.Failed;
        message.NextAttemptAt = DateTimeOffset.UtcNow.AddSeconds(
            Math.Min(300, Math.Pow(2, message.AttemptCount)));
        message.LockId = null;
        message.LockedUntil = null;
        message.LastError = exception.Message.Length > 2000
            ? exception.Message[..2000]
            : exception.Message;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogWarning(
            exception,
            "Publishing outbox message {MessageId} failed on attempt {AttemptCount}; status is {Status}",
            message.Id,
            message.AttemptCount,
            message.Status);
    }
}
