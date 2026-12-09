using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Services.Workflows;

// Give workflows a shared contract for recording actions and resource history.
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
