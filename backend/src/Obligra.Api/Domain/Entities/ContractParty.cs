namespace Obligra.Api.Domain.Entities;

// Identify a party and its role on the contract.
public sealed class ContractParty : EntityBase
{
    public Guid ContractId { get; set; }
    public Guid? CounterpartyId { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public string PartyRole { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }

    public Contract Contract { get; set; } = null!;
    public Counterparty? Counterparty { get; set; }
}
