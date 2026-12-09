using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Admin;
using Obligra.Api.Security;
using Obligra.Api.Services.Risk;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/admin")]
public sealed class AdminController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IRenewalRiskService renewalRiskService,
    IAuditService auditService) : ControllerBase
{
    [HttpGet("users")]
    [Authorize(Policy = PermissionCatalog.UsersRead)]
    public async Task<ActionResult<IReadOnlyCollection<UserAdminResponse>>> GetUsers(CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .AsNoTracking()
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .OrderBy(x => x.FullName)
            .Select(x => new UserAdminResponse
            {
                Id = x.Id,
                FullName = x.FullName,
                Email = x.Email,
                Department = x.Department,
                IsActive = x.IsActive,
                LastLoginAt = x.LastLoginAt,
                Roles = x.UserRoles.Select(r => r.Role.Name).ToArray()
            })
            .ToArrayAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("feature-flags")]
    [Authorize(Policy = PermissionCatalog.UsersRead)]
    public async Task<ActionResult<IReadOnlyCollection<FeatureFlagResponse>>> GetFeatureFlags(CancellationToken cancellationToken)
    {
        var flags = await dbContext.FeatureFlags
            .AsNoTracking()
            .OrderBy(x => x.Key)
            .Select(x => new FeatureFlagResponse
            {
                Id = x.Id,
                Key = x.Key,
                Description = x.Description,
                IsEnabled = x.IsEnabled,
                Audience = x.Audience,
                UpdatedAt = x.UpdatedAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(flags);
    }

    [HttpPut("feature-flags/{key}")]
    [Authorize(Policy = PermissionCatalog.FeatureFlagsWrite)]
    public async Task<IActionResult> UpdateFeatureFlag(
        string key,
        [FromBody] UpdateFeatureFlagRequest request,
        CancellationToken cancellationToken)
    {
        var flag = await dbContext.FeatureFlags
            .SingleOrDefaultAsync(x => x.Key == key, cancellationToken);

        if (flag is null)
        {
            return NotFound();
        }

        flag.IsEnabled = request.IsEnabled;
        flag.UpdatedByUserId = currentUserAccessor.UserId;

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            currentUserAccessor.UserId,
            AuditActionType.Update,
            "FeatureFlag",
            flag.Key,
            request,
            cancellationToken);

        return NoContent();
    }

    [HttpPost("tasks/refresh-risk")]
    [Authorize(Policy = PermissionCatalog.FeatureFlagsWrite)]
    public async Task<ActionResult<object>> RefreshRisk(CancellationToken cancellationToken)
    {
        var count = await renewalRiskService.RefreshRenewalRiskFlagsAsync(cancellationToken);
        return Ok(new { updated = count });
    }

    [HttpGet("reference/roles")]
    [Authorize(Policy = PermissionCatalog.UsersRead)]
    public ActionResult<IReadOnlyCollection<string>> GetRoles()
    {
        var roles = Enum.GetNames<RoleName>();
        return Ok(roles);
    }

    // Expose outbox delivery state for operations without exposing a message payload.
    [HttpGet("operations/outbox")]
    [Authorize(Policy = PermissionCatalog.FeatureFlagsWrite)]
    public async Task<ActionResult<object>> GetOutboxOperations(CancellationToken cancellationToken)
    {
        var counts = await dbContext.OutboxMessages
            .AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToArrayAsync(cancellationToken);

        var latest = await dbContext.OutboxMessages
            .AsNoTracking()
            .OrderByDescending(x => x.OccurredAt)
            .Take(20)
            .Select(x => new
            {
                x.Id,
                x.EventType,
                x.AggregateType,
                x.AggregateId,
                x.Status,
                x.AttemptCount,
                x.OccurredAt,
                x.PublishedAt,
                x.LastError,
                x.CorrelationId
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new { counts, latest });
    }
}
