namespace Obligra.Api.Domain.Enums;

// Track message delivery from pending through success or exhausted retries.
public enum OutboxMessageStatus
{
    Pending,
    Processing,
    Published,
    Failed,
    DeadLettered
}
