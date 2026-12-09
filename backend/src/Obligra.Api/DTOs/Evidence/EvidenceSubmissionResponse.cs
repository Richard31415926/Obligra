using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Evidence;

// Expose evidence metadata and review state for the review queue.
public sealed class EvidenceSubmissionResponse
{
    public required Guid Id { get; init; }
    public required Guid ObligationId { get; init; }
    public required string ObligationTitle { get; init; }
    public required string SubmittedBy { get; init; }
    public required DateTimeOffset SubmittedAt { get; init; }
    public required string FileName { get; init; }
    public required string EvidenceUri { get; init; }
    public required EvidenceReviewStatus ReviewStatus { get; init; }
    public required string? CurrentReviewer { get; init; }
}
