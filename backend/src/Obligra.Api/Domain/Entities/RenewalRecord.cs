using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Track the notice deadline and negotiation state separately from contract expiration.
public sealed class RenewalRecord : EntityBase
{
    public Guid ContractId { get; set; }
    public DateOnly RenewalWindowStart { get; set; }
    public DateOnly RenewalWindowEnd { get; set; }
    public DateOnly NoticeDeadline { get; set; }
    public bool AutoRenew { get; set; }
    public Guid RenewalOwnerUserId { get; set; }
    public RenewalNegotiationStatus NegotiationStatus { get; set; } = RenewalNegotiationStatus.NotStarted;
    public string RiskNotes { get; set; } = string.Empty;
    public string? NextAction { get; set; }
    public DateTimeOffset? LastReviewedAt { get; set; }

    public Contract Contract { get; set; } = null!;
    public User RenewalOwnerUser { get; set; } = null!;
    public ICollection<RenewalReview> Reviews { get; set; } = new List<RenewalReview>();
}
