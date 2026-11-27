using Obligra.Api.Domain.Entities;

namespace Obligra.Api.Services.Messaging;

public interface IMessageBusPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
