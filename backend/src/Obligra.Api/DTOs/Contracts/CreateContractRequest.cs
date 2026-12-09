using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Contracts;

// Define the input needed to create a contract record before activation.
public sealed class CreateContractRequest
{
    public string Title { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public ContractType ContractType { get; set; }
    public Guid CounterpartyId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public string RenewalTerms { get; set; } = string.Empty;
    public string GoverningRegion { get; set; } = string.Empty;
    public RiskTier RiskTier { get; set; } = RiskTier.Medium;
    public Guid OwnerUserId { get; set; }
    public bool AutoRenew { get; set; }
    public int NoticePeriodDays { get; set; } = 60;
    public string Summary { get; set; } = string.Empty;
}
