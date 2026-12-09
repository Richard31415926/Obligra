using Obligra.Api.Domain.Entities;

namespace Obligra.Api.Services.Messaging;

// Keep the outbox worker independent of the selected broker.
public interface IMessageBusPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
