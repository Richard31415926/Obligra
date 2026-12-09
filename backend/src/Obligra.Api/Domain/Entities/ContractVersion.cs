namespace Obligra.Api.Domain.Entities;

// Keep a numbered record of contract changes instead of overwriting version history.
public sealed class ContractVersion : EntityBase
{
    public Guid ContractId { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrent { get; set; }
    public string ChangeSummary { get; set; } = string.Empty;
    public string SnapshotJson { get; set; } = "{}";
    public Guid? ActivatedByUserId { get; set; }
    public DateTimeOffset? ActivatedAt { get; set; }

    public Contract Contract { get; set; } = null!;
}
