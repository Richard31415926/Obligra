namespace Obligra.Api.Domain.Entities;

public sealed class Tag : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#2563eb";

    public ICollection<ContractTag> ContractTags { get; set; } = new List<ContractTag>();
}
