using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Evidence;

// Supply a dated trail of decisions without overwriting the current submission status.
public sealed class EvidenceReviewHistoryItemResponse
{
    public required Guid Id { get; init; }
    public required string ReviewerName { get; init; }
    public required EvidenceReviewStatus Decision { get; init; }
    public required string Notes { get; init; }
    public required string? RejectionReason { get; init; }
    public required DateTimeOffset ReviewedAt { get; init; }
}
