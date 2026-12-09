using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Renewals;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;
using Obligra.Api.Services.Messaging;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/renewals")]
[Authorize(Policy = PermissionCatalog.RenewalsRead)]
public sealed class RenewalsController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IAuditService auditService) : ControllerBase
{
    [HttpGet]
    // The renewal list is driven by notice deadlines, which are distinct from expiration dates.
    public async Task<ActionResult<PagedResponse<RenewalListItemResponse>>> GetRenewals(
        [FromQuery] RenewalListQuery query,
        CancellationToken cancellationToken)
    {
        var renewals = dbContext.RenewalRecords
            .AsNoTracking()
            .Include(x => x.Contract)
                .ThenInclude(x => x.Counterparty)
            .Include(x => x.RenewalOwnerUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            renewals = renewals.Where(x =>
                x.Contract.Title.ToLower().Contains(search) ||
                x.Contract.Counterparty.Name.ToLower().Contains(search));
        }

        if (query.NegotiationStatus.HasValue)
        {
            renewals = renewals.Where(x => x.NegotiationStatus == query.NegotiationStatus.Value);
        }

        if (query.AutoRenew.HasValue)
        {
            renewals = renewals.Where(x => x.AutoRenew == query.AutoRenew.Value);
        }

        if (query.NoticeBefore.HasValue)
        {
            renewals = renewals.Where(x => x.NoticeDeadline <= query.NoticeBefore.Value);
        }

        if (query.RenewalOwnerUserId.HasValue)
        {
            renewals = renewals.Where(x => x.RenewalOwnerUserId == query.RenewalOwnerUserId.Value);
        }

        renewals = (query.SortDirection?.ToLowerInvariant()) switch
        {
            "asc" => renewals.OrderBy(x => x.NoticeDeadline),
            _ => renewals.OrderByDescending(x => x.NoticeDeadline)
        };

        var total = await renewals.CountAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = await renewals
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new RenewalListItemResponse
            {
                Id = x.Id,
                ContractId = x.ContractId,
                ContractTitle = x.Contract.Title,
                CounterpartyName = x.Contract.Counterparty.Name,
                NoticeDeadline = x.NoticeDeadline,
                RenewalWindowStart = x.RenewalWindowStart,
                RenewalWindowEnd = x.RenewalWindowEnd,
                AutoRenew = x.AutoRenew,
                NegotiationStatus = x.NegotiationStatus,
                RenewalOwnerName = x.RenewalOwnerUser.FullName,
                DaysUntilNotice = x.NoticeDeadline.DayNumber - today.DayNumber,
                RiskNotes = x.RiskNotes
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<RenewalListItemResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.RenewalsWrite)]
    public async Task<IActionResult> UpdateRenewal(
        Guid id,
        [FromBody] UpdateRenewalRequest request,
        CancellationToken cancellationToken)
    {
        var renewal = await dbContext.RenewalRecords
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (renewal is null)
        {
            return NotFound();
        }

        renewal.NegotiationStatus = request.NegotiationStatus;
        renewal.RiskNotes = request.RiskNotes;
        renewal.NextAction = request.NextAction;
        if (request.RenewalOwnerUserId.HasValue)
        {
            renewal.RenewalOwnerUserId = request.RenewalOwnerUserId.Value;
        }
        renewal.LastReviewedAt = DateTimeOffset.UtcNow;

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.RenewalUpdated,
            "RenewalRecord",
            renewal.Id,
            new
            {
                renewal.Id,
                renewal.ContractId,
                renewal.NegotiationStatus,
                renewal.RenewalOwnerUserId,
                renewal.NextAction,
                UpdatedByUserId = currentUserAccessor.UserId
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            currentUserAccessor.UserId,
            AuditActionType.Update,
            "RenewalRecord",
            renewal.Id.ToString(),
            request,
            cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<ActionResult<IReadOnlyCollection<RenewalReviewResponse>>> GetReviews(
        Guid id,
        CancellationToken cancellationToken)
    {
        var reviews = await dbContext.RenewalReviews
            .AsNoTracking()
            .Include(x => x.ReviewerUser)
            .Where(x => x.RenewalRecordId == id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new RenewalReviewResponse
            {
                Id = x.Id,
                ReviewerName = x.ReviewerUser.FullName,
                Outcome = x.Outcome,
                Notes = x.Notes,
                ReviewedAt = x.CreatedAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(reviews);
    }

    [HttpPost("{id:guid}/reviews")]
    [Authorize(Policy = PermissionCatalog.RenewalsWrite)]
    public async Task<IActionResult> AddReview(
        Guid id,
        [FromBody] AddRenewalReviewRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        var renewal = await dbContext.RenewalRecords
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (renewal is null)
        {
            return NotFound();
        }

        dbContext.RenewalReviews.Add(new RenewalReview
        {
            RenewalRecordId = id,
            ReviewerUserId = actor,
            Outcome = request.Outcome,
            Notes = request.Notes
        });

        renewal.LastReviewedAt = DateTimeOffset.UtcNow;
        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.RenewalReviewed,
            "RenewalRecord",
            renewal.Id,
            new
            {
                renewal.Id,
                renewal.ContractId,
                ReviewerUserId = actor,
                request.Outcome,
                ReviewedAt = renewal.LastReviewedAt
            });
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actor,
            AuditActionType.Review,
            "RenewalRecord",
            id.ToString(),
            request,
            cancellationToken);

        return NoContent();
    }
}
