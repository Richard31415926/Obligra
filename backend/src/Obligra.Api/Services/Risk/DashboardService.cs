using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Risk;

public sealed class DashboardService(
    ObligraDbContext dbContext,
    IOptions<RiskOptions> riskOptions) : IDashboardService
{
    public async Task<ManagementDashboardResponse> GetManagementDashboardAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dueSoon = today.AddDays(riskOptions.Value.DueSoonDays);

        var obligations = dbContext.Obligations.AsNoTracking();

        var upcomingDueCount = await obligations.CountAsync(x => x.DueDate >= today && x.DueDate <= dueSoon && x.Status != ObligationStatus.Satisfied, cancellationToken);
        var overdueCount = await obligations.CountAsync(x => x.DueDate < today && x.Status != ObligationStatus.Satisfied, cancellationToken);
        var atRiskCount = await obligations.CountAsync(
            x => x.Status == ObligationStatus.AtRisk ||
                 x.Status == ObligationStatus.Overdue ||
                 x.Status == ObligationStatus.Breached,
            cancellationToken);

        var evidenceBacklogCount = await dbContext.EvidenceSubmissions
            .AsNoTracking()
            .CountAsync(x => x.ReviewStatus == EvidenceReviewStatus.Pending, cancellationToken);

        var renewalNoticeCount = await dbContext.RenewalRecords
            .AsNoTracking()
            .CountAsync(x => x.NoticeDeadline <= dueSoon, cancellationToken);

        // This satisfaction metric counts parent obligations, not individual recurrence cycles.
        var satisfiedCount = await obligations.CountAsync(x => x.Status == ObligationStatus.Satisfied, cancellationToken);
        var totalCount = await obligations.CountAsync(cancellationToken);
        var satisfactionRate = totalCount == 0 ? 0 : Math.Round((decimal)satisfiedCount / totalCount * 100, 2);

        var byCategory = await obligations
            .GroupBy(x => x.Category)
            .Select(group => new CategoryBreakdownItem
            {
                Category = group.Key.ToString(),
                Count = group.Count()
            })
            .ToArrayAsync(cancellationToken);

        var byOwner = await dbContext.Obligations
            .AsNoTracking()
            .Where(x => x.Status != ObligationStatus.Satisfied)
            .Join(dbContext.Users.AsNoTracking(), o => o.OwnerUserId, u => u.Id, (o, u) => new { u.FullName })
            .GroupBy(x => x.FullName)
            .Select(group => new OwnerBreakdownItem
            {
                OwnerName = group.Key,
                OpenCount = group.Count()
            })
            .OrderByDescending(x => x.OpenCount)
            .Take(10)
            .ToArrayAsync(cancellationToken);

        var counterpartyExposure = await dbContext.Contracts
            .AsNoTracking()
            .Select(contract => new CounterpartyRiskItem
            {
                CounterpartyName = contract.Counterparty.Name,
                AtRiskObligations = contract.Obligations.Count(o => o.Status == ObligationStatus.AtRisk || o.Status == ObligationStatus.Overdue),
                ServiceCreditExposure = contract.ServiceCreditEvents.Sum(e => e.Amount)
            })
            .OrderByDescending(x => x.AtRiskObligations)
            .ThenByDescending(x => x.ServiceCreditExposure)
            .Take(10)
            .ToArrayAsync(cancellationToken);

        var currentMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var trendPoints = new List<TrendPoint>();

        // Include zero-value months to keep the six-month trend continuous.
        for (var i = 5; i >= 0; i--)
        {
            var month = currentMonth.AddMonths(-i);
            var monthEnd = month.AddMonths(1);
            var monthStartDate = DateOnly.FromDateTime(month);
            var monthEndDate = DateOnly.FromDateTime(monthEnd);
            var monthTotal = await dbContext.ServiceCreditEvents
                .AsNoTracking()
                .Where(x => x.EventDate >= monthStartDate && x.EventDate < monthEndDate)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;

            trendPoints.Add(new TrendPoint
            {
                Label = month.ToString("yyyy-MM"),
                Value = monthTotal
            });
        }

        return new ManagementDashboardResponse
        {
            UpcomingDueCount = upcomingDueCount,
            OverdueCount = overdueCount,
            AtRiskCount = atRiskCount,
            EvidenceBacklogCount = evidenceBacklogCount,
            RenewalNoticeCount = renewalNoticeCount,
            SatisfactionRate = satisfactionRate,
            ObligationsByCategory = byCategory,
            ObligationsByOwner = byOwner,
            CounterpartyExposure = counterpartyExposure,
            ServiceCreditTrend = trendPoints
        };
    }
}
