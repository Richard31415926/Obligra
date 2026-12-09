using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Obligations;

// Combine execution details, evidence, recurrence and dependencies for the detail screen.
public sealed class ObligationDetailResponse
{
    public required Guid Id { get; init; }
    public required Guid ContractId { get; init; }
    public required string ContractTitle { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required ObligationCategory Category { get; init; }
    public required ObligationStatus Status { get; init; }
    public required string OwnerName { get; init; }
    public required string? ReviewerName { get; init; }
    public required DateOnly? DueDate { get; init; }
    public required bool IsRecurring { get; init; }
    public required string? RecurrenceRule { get; init; }
    public required bool RequiresEvidence { get; init; }
    public required int SeverityScore { get; init; }
    public required int ImpactScore { get; init; }
    public required string? FailureImpact { get; init; }
    public required string? SuccessCriteria { get; init; }
    public required IReadOnlyCollection<ObligationCycleDto> Cycles { get; init; }
    public required IReadOnlyCollection<ObligationDependencyDto> Dependencies { get; init; }
    public required IReadOnlyCollection<ObligationCommentDto> Comments { get; init; }
    public required IReadOnlyCollection<ObligationTimelineItemDto> Timeline { get; init; }
}

public sealed class ObligationCycleDto
{
    public required Guid Id { get; init; }
    public required string Label { get; init; }
    public required DateOnly PeriodStart { get; init; }
    public required DateOnly PeriodEnd { get; init; }
    public required DateOnly DueDate { get; init; }
    public required ObligationStatus Status { get; init; }
    public required decimal RiskScore { get; init; }
}

public sealed class ObligationDependencyDto
{
    public required Guid DependencyId { get; init; }
    public required Guid PredecessorId { get; init; }
    public required string PredecessorTitle { get; init; }
    public required ObligationStatus PredecessorStatus { get; init; }
    public required bool IsHardBlock { get; init; }
}

public sealed class ObligationCommentDto
{
    public required Guid Id { get; init; }
    public required string Body { get; init; }
    public required string CreatedBy { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

public sealed class ObligationTimelineItemDto
{
    public required DateTimeOffset Timestamp { get; init; }
    public required string Event { get; init; }
    public required string Actor { get; init; }
    public required string Details { get; init; }
}
