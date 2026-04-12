namespace Obligra.Api.Domain.Entities;

public sealed class ContractTag
{
    public Guid ContractId { get; set; }
    public Guid TagId { get; set; }

    public Contract Contract { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}
