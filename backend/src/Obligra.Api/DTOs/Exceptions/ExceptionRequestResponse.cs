using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Exceptions;

// Expose both the requested exception and the resulting decision.
public sealed class ExceptionRequestResponse
{
    public required Guid Id { get; init; }
    public required Guid ObligationId { get; init; }
    public required string ObligationTitle { get; init; }
    public required ExceptionType Type { get; init; }
    public required ExceptionStatus Status { get; init; }
    public required DateOnly OriginalDueDate { get; init; }
    public required DateOnly? RequestedDueDate { get; init; }
    public required DateOnly? NewDueDate { get; init; }
    public required string RequestedBy { get; init; }
    public required string? ApproverName { get; init; }
    public required string Justification { get; init; }
    public required string? DecisionNotes { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
