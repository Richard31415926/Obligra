using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Contracts;

// Accept editable contract fields without exposing the persistence entity.
public sealed class UpdateContractRequest
{
    public string Title { get; set; } = string.Empty;
    public ContractStatus Status { get; set; }
    public RiskTier RiskTier { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public string RenewalTerms { get; set; } = string.Empty;
    public string GoverningRegion { get; set; } = string.Empty;
    public Guid OwnerUserId { get; set; }
    public bool AutoRenew { get; set; }
    public int NoticePeriodDays { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? RenewalRiskNotes { get; set; }
}
