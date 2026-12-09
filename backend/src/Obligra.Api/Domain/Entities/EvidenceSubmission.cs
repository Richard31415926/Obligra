using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Reference the submitted evidence and its current review state.
public sealed class EvidenceSubmission : EntityBase
{
    public Guid ObligationId { get; set; }
    public Guid? ObligationCycleId { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string EvidenceUri { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public EvidenceReviewStatus ReviewStatus { get; set; } = EvidenceReviewStatus.Pending;
    public Guid? CurrentReviewerUserId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }

    public Obligation Obligation { get; set; } = null!;
    public ObligationCycle? ObligationCycle { get; set; }
    public User SubmittedByUser { get; set; } = null!;
    public User? CurrentReviewerUser { get; set; }
    public ICollection<EvidenceReview> Reviews { get; set; } = new List<EvidenceReview>();
}
