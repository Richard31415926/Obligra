using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Common;

// Return the execution backlog and due work for the signed-in operator.
public sealed class OperationsWorkspaceResponse
{
    public required int MyDueSoonCount { get; init; }
    public required int MyOverdueCount { get; init; }
    public required int PendingEvidenceReviews { get; init; }
    public required int OpenExceptionRequests { get; init; }
    public required IReadOnlyCollection<MyWorkItem> NextItems { get; init; }
}

public sealed class MyWorkItem
{
    public required Guid ObligationId { get; init; }
    public required string Title { get; init; }
    public required string ContractTitle { get; init; }
    public required DateOnly? DueDate { get; init; }
    public required ObligationStatus Status { get; init; }
}
