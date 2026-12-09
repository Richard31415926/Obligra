using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Record the review decision and rationale separately from the submission state.
public sealed class EvidenceReview : EntityBase
{
    public Guid EvidenceSubmissionId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public EvidenceReviewStatus Decision { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }

    public EvidenceSubmission EvidenceSubmission { get; set; } = null!;
    public User ReviewerUser { get; set; } = null!;
}
