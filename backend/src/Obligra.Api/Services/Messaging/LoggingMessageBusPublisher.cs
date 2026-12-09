using Obligra.Api.Domain.Entities;

namespace Obligra.Api.Services.Messaging;

// Use log-based event delivery in environments without a managed broker.
public sealed class LoggingMessageBusPublisher(
    ILogger<LoggingMessageBusPublisher> logger) : IMessageBusPublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Published integration event {EventType} ({MessageId}) through the local logging transport",
            message.EventType,
            message.Id);

        return Task.CompletedTask;
    }
}
