using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Renewals;

public sealed class UpdateRenewalRequest
{
    public RenewalNegotiationStatus NegotiationStatus { get; set; }
    public string RiskNotes { get; set; } = string.Empty;
    public string? NextAction { get; set; }
    public Guid? RenewalOwnerUserId { get; set; }
}
