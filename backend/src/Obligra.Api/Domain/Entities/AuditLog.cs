using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Preserve the actor, action and target used to reconstruct a resource timeline.
public sealed class AuditLog : EntityBase
{
    public Guid? ActorUserId { get; set; }
    public AuditActionType ActionType { get; set; }
    public string TargetResourceType { get; set; } = string.Empty;
    public string TargetResourceId { get; set; } = string.Empty;
    public string MetadataJson { get; set; } = "{}";
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public string CorrelationId { get; set; } = string.Empty;

    public User? ActorUser { get; set; }
}
