namespace Obligra.Api.DTOs.Common;

// Return portfolio-level metrics, breakdowns and risk signals together.
public sealed class ManagementDashboardResponse
{
    public required int UpcomingDueCount { get; init; }
    public required int OverdueCount { get; init; }
    public required int AtRiskCount { get; init; }
    public required int EvidenceBacklogCount { get; init; }
    public required int RenewalNoticeCount { get; init; }
    public required decimal SatisfactionRate { get; init; }
    public required IReadOnlyCollection<CategoryBreakdownItem> ObligationsByCategory { get; init; }
    public required IReadOnlyCollection<OwnerBreakdownItem> ObligationsByOwner { get; init; }
    public required IReadOnlyCollection<CounterpartyRiskItem> CounterpartyExposure { get; init; }
    public required IReadOnlyCollection<TrendPoint> ServiceCreditTrend { get; init; }
}

public sealed class CategoryBreakdownItem
{
    public required string Category { get; init; }
    public required int Count { get; init; }
}

public sealed class OwnerBreakdownItem
{
    public required string OwnerName { get; init; }
    public required int OpenCount { get; init; }
}

public sealed class CounterpartyRiskItem
{
    public required string CounterpartyName { get; init; }
    public required int AtRiskObligations { get; init; }
    public required decimal ServiceCreditExposure { get; init; }
}

public sealed class TrendPoint
{
    public required string Label { get; init; }
    public required decimal Value { get; init; }
}
