using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;

namespace Obligra.Api.DTOs.Audit;

// Filter audit history by actor, resource, or date before applying pagination.
public sealed class AuditLogQuery : PagedRequest
{
    public string? ResourceType { get; set; }
    public Guid? ActorUserId { get; set; }
    public AuditActionType? ActionType { get; set; }
}
