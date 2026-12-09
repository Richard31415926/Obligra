using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Track a contract checkpoint independently of recurring obligations.
public sealed class Milestone : EntityBase
{
    public Guid ContractId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public MilestoneStatus Status { get; set; } = MilestoneStatus.Planned;
    public Guid OwnerUserId { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public Contract Contract { get; set; } = null!;
    public User OwnerUser { get; set; } = null!;
}
