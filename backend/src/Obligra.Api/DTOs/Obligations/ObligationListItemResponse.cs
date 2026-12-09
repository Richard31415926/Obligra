using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Obligations;

// Return the few fields needed to prioritize work in a dense obligation table.
public sealed class ObligationListItemResponse
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required string ContractTitle { get; init; }
    public required string CounterpartyName { get; init; }
    public required ObligationCategory Category { get; init; }
    public required ObligationStatus Status { get; init; }
    public required string OwnerName { get; init; }
    public required DateOnly? DueDate { get; init; }
    public required bool RequiresEvidence { get; init; }
    public required bool IsBlocked { get; init; }
    public required int SeverityScore { get; init; }
    public required int ImpactScore { get; init; }
}
