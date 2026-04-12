using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

public sealed class Counterparty : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public CounterpartyType Type { get; set; }
    public string Region { get; set; } = string.Empty;
    public string RiskRating { get; set; } = "Medium";
    public bool IsStrategic { get; set; }

    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}
