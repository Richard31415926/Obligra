using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Evidence;

public sealed class ReviewEvidenceRequest
{
    public EvidenceReviewStatus Decision { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
}
