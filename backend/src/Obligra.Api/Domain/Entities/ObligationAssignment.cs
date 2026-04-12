namespace Obligra.Api.Domain.Entities;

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
