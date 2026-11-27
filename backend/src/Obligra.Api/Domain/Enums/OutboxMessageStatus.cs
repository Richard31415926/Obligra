namespace Obligra.Api.Domain.Enums;

public enum OutboxMessageStatus
{
    Pending,
    Processing,
    Published,
    Failed,
    DeadLettered
}
