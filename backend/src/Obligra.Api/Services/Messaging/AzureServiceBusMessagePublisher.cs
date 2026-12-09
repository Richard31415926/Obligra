using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Messaging;

// Adapt persisted integration events to the Service Bus transport.
public sealed class AzureServiceBusMessagePublisher(
    ServiceBusClient client,
    IOptions<MessagingOptions> options) : IMessageBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusSender _sender = client.CreateSender(options.Value.TopicName);

    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var serviceBusMessage = new ServiceBusMessage(BinaryData.FromString(message.PayloadJson))
        {
            MessageId = message.Id.ToString(),
            CorrelationId = message.CorrelationId,
            Subject = message.EventType,
            ContentType = "application/json",
            ApplicationProperties =
            {
                ["aggregateType"] = message.AggregateType,
                ["aggregateId"] = message.AggregateId,
                ["schemaVersion"] = 1
            }
        };

        await _sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }

    public ValueTask DisposeAsync() => _sender.DisposeAsync();
}
