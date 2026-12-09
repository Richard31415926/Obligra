using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Obligations;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/obligations")]
[Authorize(Policy = PermissionCatalog.ObligationsRead)]
public sealed class ObligationsController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IObligationWorkflowService workflowService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ObligationListItemResponse>>> GetObligations(
        [FromQuery] ObligationListQuery query,
        CancellationToken cancellationToken)
    {
        var obligations = dbContext.Obligations
            .AsNoTracking()
            .Include(x => x.Contract)
                .ThenInclude(x => x.Counterparty)
            .Include(x => x.OwnerUser)
            .Include(x => x.DependencyPredecessors)
                .ThenInclude(x => x.PredecessorObligation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            obligations = obligations.Where(x =>
                x.Title.ToLower().Contains(search) ||
                x.Description.ToLower().Contains(search) ||
                x.Contract.Title.ToLower().Contains(search));
        }

        if (query.ContractId.HasValue)
        {
            obligations = obligations.Where(x => x.ContractId == query.ContractId.Value);
        }

        if (query.OwnerUserId.HasValue)
        {
            obligations = obligations.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        }

        if (query.CounterpartyId.HasValue)
        {
            obligations = obligations.Where(x => x.Contract.CounterpartyId == query.CounterpartyId.Value);
        }

        if (query.Status.HasValue)
        {
            obligations = obligations.Where(x => x.Status == query.Status.Value);
        }

        if (query.Category.HasValue)
        {
            obligations = obligations.Where(x => x.Category == query.Category.Value);
        }

        if (query.ContractRiskTier.HasValue)
        {
            obligations = obligations.Where(x => x.Contract.RiskTier == query.ContractRiskTier.Value);
        }

        if (query.RequiresEvidence.HasValue)
        {
            obligations = obligations.Where(x => x.RequiresEvidence == query.RequiresEvidence.Value);
        }

        if (query.DueAfter.HasValue)
        {
            obligations = obligations.Where(x => x.DueDate >= query.DueAfter.Value);
        }

        if (query.DueBefore.HasValue)
        {
            obligations = obligations.Where(x => x.DueDate <= query.DueBefore.Value);
        }

        obligations = (query.SortBy?.ToLowerInvariant(), query.SortDirection?.ToLowerInvariant()) switch
        {
            ("title", "asc") => obligations.OrderBy(x => x.Title),
            ("title", _) => obligations.OrderByDescending(x => x.Title),
            ("duedate", "asc") => obligations.OrderBy(x => x.DueDate),
            ("duedate", _) => obligations.OrderByDescending(x => x.DueDate),
            ("status", "asc") => obligations.OrderBy(x => x.Status),
            ("status", _) => obligations.OrderByDescending(x => x.Status),
            _ => obligations.OrderByDescending(x => x.UpdatedAt)
        };

        var total = await obligations.CountAsync(cancellationToken);

        var items = await obligations
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new ObligationListItemResponse
            {
                Id = x.Id,
                Title = x.Title,
                ContractTitle = x.Contract.Title,
                CounterpartyName = x.Contract.Counterparty.Name,
                Category = x.Category,
                Status = x.Status,
                OwnerName = x.OwnerUser.FullName,
                DueDate = x.DueDate,
                RequiresEvidence = x.RequiresEvidence,
                IsBlocked = x.DependencyPredecessors.Any(d => d.IsHardBlock && d.PredecessorObligation.Status != ObligationStatus.Satisfied),
                SeverityScore = x.SeverityScore,
                ImpactScore = x.ImpactScore
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<ObligationListItemResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        });
    }

    [HttpGet("{id:guid}")]
    // Load the related cycles, dependencies and timeline for a single obligation.
    public async Task<ActionResult<ObligationDetailResponse>> GetObligation(Guid id, CancellationToken cancellationToken)
    {
        var obligation = await dbContext.Obligations
            .AsNoTracking()
            .Include(x => x.Contract)
            .Include(x => x.OwnerUser)
            .Include(x => x.ReviewerUser)
            .Include(x => x.Cycles)
            .Include(x => x.DependencyPredecessors)
                .ThenInclude(x => x.PredecessorObligation)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (obligation is null)
        {
            return NotFound();
        }

        var timeline = await dbContext.AuditLogs
            .AsNoTracking()
            .Include(x => x.ActorUser)
            .Where(x => x.TargetResourceType == "Obligation" && x.TargetResourceId == id.ToString())
            .OrderByDescending(x => x.OccurredAt)
            .Take(100)
            .Select(x => new ObligationTimelineItemDto
            {
                Timestamp = x.OccurredAt,
                Event = x.ActionType.ToString(),
                Actor = x.ActorUser != null ? x.ActorUser.FullName : "System",
                Details = x.MetadataJson
            })
            .ToArrayAsync(cancellationToken);

        var comments = await dbContext.Comments
            .AsNoTracking()
            .Include(x => x.CreatedByUser)
            .Where(x => x.ResourceType == "Obligation" && x.ResourceId == id.ToString())
            .OrderByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new ObligationCommentDto
            {
                Id = x.Id,
                Body = x.Body,
                CreatedBy = x.CreatedByUser.FullName,
                CreatedAt = x.CreatedAt
            })
            .ToArrayAsync(cancellationToken);

        var response = new ObligationDetailResponse
        {
            Id = obligation.Id,
            ContractId = obligation.ContractId,
            ContractTitle = obligation.Contract.Title,
            Title = obligation.Title,
            Description = obligation.Description,
            Category = obligation.Category,
            Status = obligation.Status,
            OwnerName = obligation.OwnerUser.FullName,
            ReviewerName = obligation.ReviewerUser?.FullName,
            DueDate = obligation.DueDate,
            IsRecurring = obligation.IsRecurring,
            RecurrenceRule = obligation.RecurrenceRule,
            RequiresEvidence = obligation.RequiresEvidence,
            SeverityScore = obligation.SeverityScore,
            ImpactScore = obligation.ImpactScore,
            FailureImpact = obligation.FailureImpact,
            SuccessCriteria = obligation.SuccessCriteria,
            Cycles = obligation.Cycles
                .OrderByDescending(x => x.PeriodEnd)
                .Select(x => new ObligationCycleDto
                {
                    Id = x.Id,
                    Label = x.CycleLabel,
                    PeriodStart = x.PeriodStart,
                    PeriodEnd = x.PeriodEnd,
                    DueDate = x.DueDate,
                    Status = x.Status,
                    RiskScore = x.RiskScore
                })
                .ToArray(),
            Dependencies = obligation.DependencyPredecessors
                .Select(x => new ObligationDependencyDto
                {
                    DependencyId = x.Id,
                    PredecessorId = x.PredecessorObligationId,
                    PredecessorTitle = x.PredecessorObligation.Title,
                    PredecessorStatus = x.PredecessorObligation.Status,
                    IsHardBlock = x.IsHardBlock
                })
                .ToArray(),
            Comments = comments,
            Timeline = timeline
        };

        return Ok(response);
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = PermissionCatalog.ObligationsWrite)]
    // Delegate the business decision to the workflow service rather than trusting the UI.
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateObligationStatusRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        if (!await CanChangeObligation(id, actor, cancellationToken))
            return Forbid();
        if (!currentUserAccessor.Permissions.Contains(PermissionCatalog.ObligationsAssign) &&
            request.Status is not (ObligationStatus.InProgress or ObligationStatus.AwaitingEvidence or ObligationStatus.Satisfied))
            return Forbid();
        await workflowService.UpdateObligationStatusAsync(id, request, actor, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = PermissionCatalog.ObligationsAssign)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignObligationRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        await workflowService.AssignObligationAsync(id, request, actor, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = PermissionCatalog.ObligationsWrite)]
    public async Task<IActionResult> AddComment(
        Guid id,
        [FromBody] AddObligationCommentRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        var exists = await dbContext.Obligations.AnyAsync(x => x.Id == id, cancellationToken);
        if (!exists)
        {
            return NotFound();
        }

        if (!await CanChangeObligation(id, actor, cancellationToken))
            return Forbid();

        dbContext.Comments.Add(new Comment
        {
            ResourceType = "Obligation",
            ResourceId = id.ToString(),
            CreatedByUserId = actor,
            Body = request.Body
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("recurrence/generate")]
    [Authorize(Policy = PermissionCatalog.ObligationsAssign)]
    public async Task<ActionResult<object>> GenerateRecurringCycles(CancellationToken cancellationToken)
    {
        var created = await workflowService.GenerateRecurringCyclesAsync(
            DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(6),
            cancellationToken);

        return Ok(new { created });
    }

    private Task<bool> CanChangeObligation(Guid id, Guid actor, CancellationToken cancellationToken) =>
        currentUserAccessor.Permissions.Contains(PermissionCatalog.ObligationsAssign)
            ? Task.FromResult(true)
            : dbContext.Obligations.AnyAsync(x => x.Id == id && x.OwnerUserId == actor && x.DeletedAt == null, cancellationToken);
}
