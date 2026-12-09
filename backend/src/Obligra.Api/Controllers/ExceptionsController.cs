using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Exceptions;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/exceptions")]
public sealed class ExceptionsController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IObligationWorkflowService workflowService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.ObligationsRead)]
    public async Task<ActionResult<PagedResponse<ExceptionRequestResponse>>> GetRequests(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] ExceptionStatus? status = null,
        [FromQuery] ExceptionType? type = null,
        [FromQuery] Guid? obligationId = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var requests = dbContext.ExceptionRequests
            .AsNoTracking()
            .Include(x => x.Obligation)
            .Include(x => x.RequestedByUser)
            .Include(x => x.ApproverUser)
            .AsQueryable();

        if (status.HasValue)
        {
            requests = requests.Where(x => x.Status == status.Value);
        }

        if (type.HasValue)
        {
            requests = requests.Where(x => x.Type == type.Value);
        }

        if (obligationId.HasValue)
        {
            requests = requests.Where(x => x.ObligationId == obligationId.Value);
        }

        var total = await requests.CountAsync(cancellationToken);
        var items = await requests
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ExceptionRequestResponse
            {
                Id = x.Id,
                ObligationId = x.ObligationId,
                ObligationTitle = x.Obligation.Title,
                Type = x.Type,
                Status = x.Status,
                OriginalDueDate = x.OriginalDueDate,
                RequestedDueDate = x.RequestedDueDate,
                NewDueDate = x.NewDueDate,
                RequestedBy = x.RequestedByUser.FullName,
                ApproverName = x.ApproverUser != null ? x.ApproverUser.FullName : null,
                Justification = x.Justification,
                DecisionNotes = x.DecisionNotes,
                CreatedAt = x.CreatedAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<ExceptionRequestResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.ExceptionsRequest)]
    public async Task<ActionResult<object>> RequestException(
        [FromBody] CreateExceptionRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        if (!currentUserAccessor.Permissions.Contains(PermissionCatalog.ObligationsAssign) &&
            !await dbContext.Obligations.AnyAsync(x => x.Id == request.ObligationId && x.OwnerUserId == actor &&
                x.DeletedAt == null, cancellationToken))
            return Forbid();
        var exception = await workflowService.CreateExceptionRequestAsync(request, actor, cancellationToken);
        return CreatedAtAction(nameof(GetRequests), new { id = exception.Id }, new { exception.Id });
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = PermissionCatalog.ExceptionsReview)]
    // Decision handling belongs to the workflow service, including any due-date changes.
    public async Task<IActionResult> ReviewException(
        Guid id,
        [FromBody] ReviewExceptionRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        if (await dbContext.ExceptionRequests.AnyAsync(x => x.Id == id && x.RequestedByUserId == actor, cancellationToken))
            return Forbid();
        await workflowService.ReviewExceptionRequestAsync(id, request, actor, cancellationToken);
        return NoContent();
    }
}
