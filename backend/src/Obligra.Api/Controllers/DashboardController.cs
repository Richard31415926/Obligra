using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.Security;
using Obligra.Api.Services.Risk;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(
    IDashboardService dashboardService,
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    [HttpGet("management")]
    [Authorize(Policy = PermissionCatalog.DashboardRead)]
    public async Task<ActionResult<ManagementDashboardResponse>> GetManagementDashboard(
        CancellationToken cancellationToken)
    {
        var data = await dashboardService.GetManagementDashboardAsync(cancellationToken);
        return Ok(data);
    }

    [HttpGet("operations")]
    [Authorize(Policy = PermissionCatalog.ObligationsRead)]
    public async Task<ActionResult<OperationsWorkspaceResponse>> GetOperationsWorkspace(
        CancellationToken cancellationToken)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dueSoon = today.AddDays(14);

        var mine = dbContext.Obligations.AsNoTracking().Where(x => x.OwnerUserId == userId);

        var dueSoonCount = await mine.CountAsync(x => x.DueDate >= today && x.DueDate <= dueSoon && x.Status != ObligationStatus.Satisfied, cancellationToken);
        var overdueCount = await mine.CountAsync(x => x.DueDate < today && x.Status != ObligationStatus.Satisfied, cancellationToken);

        var pendingEvidence = await dbContext.EvidenceSubmissions
            .AsNoTracking()
            .CountAsync(x => x.CurrentReviewerUserId == userId && x.ReviewStatus == EvidenceReviewStatus.Pending, cancellationToken);

        var openExceptions = await dbContext.ExceptionRequests
            .AsNoTracking()
            .CountAsync(x => x.RequestedByUserId == userId && x.Status == ExceptionStatus.Pending, cancellationToken);

        var nextItems = await mine
            .Include(x => x.Contract)
            .Where(x => x.Status != ObligationStatus.Satisfied)
            .OrderBy(x => x.DueDate)
            .Take(12)
            .Select(x => new MyWorkItem
            {
                ObligationId = x.Id,
                Title = x.Title,
                ContractTitle = x.Contract.Title,
                DueDate = x.DueDate,
                Status = x.Status
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new OperationsWorkspaceResponse
        {
            MyDueSoonCount = dueSoonCount,
            MyOverdueCount = overdueCount,
            PendingEvidenceReviews = pendingEvidence,
            OpenExceptionRequests = openExceptions,
            NextItems = nextItems
        });
    }
}
