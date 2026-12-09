namespace Obligra.Api.Domain.Entities;

// Keep ownership changes as historical records rather than storing only the current owner.
public sealed class ObligationAssignment : EntityBase
{
    public Guid ObligationId { get; set; }
    public Guid AssignedUserId { get; set; }
    public Guid AssignedByUserId { get; set; }
    public string AssignmentRole { get; set; } = "Owner";
    public bool IsPrimary { get; set; }

    public Obligation Obligation { get; set; } = null!;
    public User AssignedUser { get; set; } = null!;
}
