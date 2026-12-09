using System.Text.Json;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Services.Workflows;

// Persist action, actor, target and correlation data for resource history and audit queries.
public sealed class AuditService(
    ObligraDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : IAuditService
{
    public async Task WriteAsync(
        Guid? actorUserId,
        AuditActionType actionType,
        string targetResourceType,
        string targetResourceId,
        object metadata,
        CancellationToken cancellationToken)
    {
        // Reuse the HTTP trace identifier when present; background callers still receive a searchable correlation value.
        var correlationId = httpContextAccessor.HttpContext?.TraceIdentifier
            ?? Guid.NewGuid().ToString("N");

        dbContext.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorUserId,
            ActionType = actionType,
            TargetResourceType = targetResourceType,
            TargetResourceId = targetResourceId,
            MetadataJson = JsonSerializer.Serialize(metadata),
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = correlationId
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
