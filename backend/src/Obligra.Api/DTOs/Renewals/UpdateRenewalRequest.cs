using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Renewals;

// Accept changes to timing, ownership and negotiation state without changing the contract itself.
public sealed class UpdateRenewalRequest
{
    public RenewalNegotiationStatus NegotiationStatus { get; set; }
    public string RiskNotes { get; set; } = string.Empty;
    public string? NextAction { get; set; }
    public Guid? RenewalOwnerUserId { get; set; }
}
