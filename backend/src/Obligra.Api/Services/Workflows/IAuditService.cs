using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Services.Workflows;

public interface IAuditService
{
    Task WriteAsync(
        Guid? actorUserId,
        AuditActionType actionType,
        string targetResourceType,
        string targetResourceId,
        object metadata,
        CancellationToken cancellationToken);
}
