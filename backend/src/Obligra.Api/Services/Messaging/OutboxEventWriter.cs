using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;

namespace Obligra.Api.Services.Messaging;

// Stage integration events in the same EF context as workflow changes.
public static class OutboxEventWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static OutboxMessage EnqueueIntegrationEvent(
        this ObligraDbContext dbContext,
        string eventType,
        string aggregateType,
        Guid aggregateId,
        object payload)
    {
        var message = new OutboxMessage
        {
            EventType = eventType,
            AggregateType = aggregateType,
            AggregateId = aggregateId.ToString(),
            PayloadJson = JsonSerializer.Serialize(payload, SerializerOptions),
            CorrelationId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N")
        };

        dbContext.OutboxMessages.Add(message);
        return message;
    }
}
