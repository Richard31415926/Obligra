using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.DTOs.Audit;
using Obligra.Api.DTOs.Common;
using Obligra.Api.Security;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/audit")]
[Authorize(Policy = PermissionCatalog.AuditRead)]
public sealed class AuditController(ObligraDbContext dbContext) : ControllerBase
{
    // Filter and page the resource history without changing the original audit events.
    [HttpGet]
    public async Task<ActionResult<PagedResponse<AuditLogResponse>>> GetAuditLogs(
        [FromQuery] AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        var logs = dbContext.AuditLogs
            .AsNoTracking()
            .Include(x => x.ActorUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.ResourceType))
        {
            logs = logs.Where(x => x.TargetResourceType == query.ResourceType);
        }

        if (query.ActorUserId.HasValue)
        {
            logs = logs.Where(x => x.ActorUserId == query.ActorUserId.Value);
        }

        if (query.ActionType.HasValue)
        {
            logs = logs.Where(x => x.ActionType == query.ActionType.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            logs = logs.Where(x =>
                x.TargetResourceId.ToLower().Contains(search) ||
                x.TargetResourceType.ToLower().Contains(search) ||
                x.MetadataJson.ToLower().Contains(search));
        }

        var total = await logs.CountAsync(cancellationToken);
        var items = await logs
            .OrderByDescending(x => x.OccurredAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new AuditLogResponse
            {
                Id = x.Id,
                OccurredAt = x.OccurredAt,
                ActionType = x.ActionType,
                TargetResourceType = x.TargetResourceType,
                TargetResourceId = x.TargetResourceId,
                ActorName = x.ActorUser != null ? x.ActorUser.FullName : null,
                CorrelationId = x.CorrelationId,
                MetadataJson = x.MetadataJson
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<AuditLogResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        });
    }
}
