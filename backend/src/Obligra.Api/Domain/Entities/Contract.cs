using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// The contract anchors obligations, renewal records and service-credit exposure.
public sealed class Contract : EntityBase
{
    public string Title { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public ContractType ContractType { get; set; }
    public Guid CounterpartyId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public string RenewalTerms { get; set; } = string.Empty;
    public string GoverningRegion { get; set; } = string.Empty;
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public RiskTier RiskTier { get; set; } = RiskTier.Medium;
    public Guid OwnerUserId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public bool AutoRenew { get; set; }
    public int NoticePeriodDays { get; set; } = 60;
    public string? RenewalRiskNotes { get; set; }

    public Counterparty Counterparty { get; set; } = null!;
    public User OwnerUser { get; set; } = null!;
    public ICollection<ContractVersion> Versions { get; set; } = new List<ContractVersion>();
    public ICollection<ContractDocument> Documents { get; set; } = new List<ContractDocument>();
    public ICollection<ContractParty> Parties { get; set; } = new List<ContractParty>();
    public ICollection<Obligation> Obligations { get; set; } = new List<Obligation>();
    public ICollection<Milestone> Milestones { get; set; } = new List<Milestone>();
    public ICollection<RenewalRecord> RenewalRecords { get; set; } = new List<RenewalRecord>();
    public ICollection<ServiceCreditEvent> ServiceCreditEvents { get; set; } = new List<ServiceCreditEvent>();
    public ICollection<ContractTag> ContractTags { get; set; } = new List<ContractTag>();
}
