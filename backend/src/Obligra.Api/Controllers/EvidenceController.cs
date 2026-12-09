using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Evidence;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/evidence")]
public sealed class EvidenceController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IObligationWorkflowService workflowService) : ControllerBase
{
    [HttpGet("submissions")]
    [Authorize(Policy = PermissionCatalog.ObligationsRead)]
    public async Task<ActionResult<PagedResponse<EvidenceSubmissionResponse>>> GetSubmissions(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] EvidenceReviewStatus? status = null,
        [FromQuery] Guid? reviewerUserId = null,
        [FromQuery] Guid? obligationId = null,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var submissions = dbContext.EvidenceSubmissions
            .AsNoTracking()
            .Include(x => x.Obligation)
            .Include(x => x.SubmittedByUser)
            .Include(x => x.CurrentReviewerUser)
            .AsQueryable();

        if (status.HasValue)
        {
            submissions = submissions.Where(x => x.ReviewStatus == status.Value);
        }

        if (reviewerUserId.HasValue)
        {
            submissions = submissions.Where(x => x.CurrentReviewerUserId == reviewerUserId.Value);
        }

        if (obligationId.HasValue)
        {
            submissions = submissions.Where(x => x.ObligationId == obligationId.Value);
        }

        var total = await submissions.CountAsync(cancellationToken);
        var items = await submissions
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new EvidenceSubmissionResponse
            {
                Id = x.Id,
                ObligationId = x.ObligationId,
                ObligationTitle = x.Obligation.Title,
                SubmittedBy = x.SubmittedByUser.FullName,
                SubmittedAt = x.CreatedAt,
                FileName = x.FileName,
                EvidenceUri = x.EvidenceUri,
                ReviewStatus = x.ReviewStatus,
                CurrentReviewer = x.CurrentReviewerUser != null ? x.CurrentReviewerUser.FullName : null
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<EvidenceSubmissionResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    [HttpGet("submissions/pending")]
    [Authorize(Policy = PermissionCatalog.EvidenceReview)]
    public async Task<ActionResult<IReadOnlyCollection<EvidenceSubmissionResponse>>> GetPending(
        CancellationToken cancellationToken)
    {
        var items = await dbContext.EvidenceSubmissions
            .AsNoTracking()
            .Include(x => x.Obligation)
            .Include(x => x.SubmittedByUser)
            .Include(x => x.CurrentReviewerUser)
            .Where(x => x.ReviewStatus == EvidenceReviewStatus.Pending)
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .Select(x => new EvidenceSubmissionResponse
            {
                Id = x.Id,
                ObligationId = x.ObligationId,
                ObligationTitle = x.Obligation.Title,
                SubmittedBy = x.SubmittedByUser.FullName,
                SubmittedAt = x.CreatedAt,
                FileName = x.FileName,
                EvidenceUri = x.EvidenceUri,
                ReviewStatus = x.ReviewStatus,
                CurrentReviewer = x.CurrentReviewerUser != null ? x.CurrentReviewerUser.FullName : null
            })
            .ToArrayAsync(cancellationToken);

        return Ok(items);
    }

    [HttpPost("submissions")]
    [Authorize(Policy = PermissionCatalog.EvidenceSubmit)]
    public async Task<ActionResult<object>> Submit(
        [FromBody] SubmitEvidenceRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        if (!currentUserAccessor.Permissions.Contains(PermissionCatalog.ObligationsAssign) &&
            !await dbContext.Obligations.AnyAsync(x => x.Id == request.ObligationId && x.OwnerUserId == actor &&
                x.DeletedAt == null, cancellationToken))
            return Forbid();
        var submission = await workflowService.SubmitEvidenceAsync(request, actor, cancellationToken);
        return CreatedAtAction(nameof(GetSubmissions), new { id = submission.Id }, new { submission.Id });
    }

    [HttpPost("submissions/{id:guid}/review")]
    [Authorize(Policy = PermissionCatalog.EvidenceReview)]
    // Keep review decisions in the workflow service so API clients share the same rules.
    public async Task<IActionResult> Review(
        Guid id,
        [FromBody] ReviewEvidenceRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        if (await dbContext.EvidenceSubmissions.AnyAsync(x => x.Id == id && x.SubmittedByUserId == actor, cancellationToken))
            return Forbid();
        await workflowService.ReviewEvidenceAsync(id, request, actor, cancellationToken);
        return NoContent();
    }

    [HttpGet("submissions/{id:guid}/reviews")]
    [Authorize(Policy = PermissionCatalog.ObligationsRead)]
    public async Task<ActionResult<IReadOnlyCollection<EvidenceReviewHistoryItemResponse>>> GetReviewHistory(
        Guid id,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.EvidenceSubmissions.AnyAsync(x => x.Id == id, cancellationToken);
        if (!exists)
        {
            return NotFound();
        }

        var items = await dbContext.EvidenceReviews
            .AsNoTracking()
            .Include(x => x.ReviewerUser)
            .Where(x => x.EvidenceSubmissionId == id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new EvidenceReviewHistoryItemResponse
            {
                Id = x.Id,
                ReviewerName = x.ReviewerUser.FullName,
                Decision = x.Decision,
                Notes = x.Notes,
                RejectionReason = x.RejectionReason,
                ReviewedAt = x.CreatedAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(items);
    }
}
