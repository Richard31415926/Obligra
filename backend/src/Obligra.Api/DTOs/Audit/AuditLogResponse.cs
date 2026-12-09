using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Audit;

// Expose an audit event with enough identity and target information to investigate a change.
public sealed class AuditLogResponse
{
    public required Guid Id { get; init; }
    public required DateTimeOffset OccurredAt { get; init; }
    public required AuditActionType ActionType { get; init; }
    public required string TargetResourceType { get; init; }
    public required string TargetResourceId { get; init; }
    public required string? ActorName { get; init; }
    public required string CorrelationId { get; init; }
    public required string MetadataJson { get; init; }
}
