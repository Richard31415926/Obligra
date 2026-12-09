using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Track the deadline and outcome of one period without replacing other occurrences.
public sealed class ObligationCycle : EntityBase
{
    public Guid ObligationId { get; set; }
    public string CycleLabel { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public DateOnly DueDate { get; set; }
    public ObligationStatus Status { get; set; } = ObligationStatus.Active;
    public decimal RiskScore { get; set; }
    public bool IsLocked { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public Guid? ClosedByUserId { get; set; }

    public Obligation Obligation { get; set; } = null!;
    public ICollection<EvidenceSubmission> EvidenceSubmissions { get; set; } = new List<EvidenceSubmission>();
    public ICollection<ExceptionRequest> ExceptionRequests { get; set; } = new List<ExceptionRequest>();
}
