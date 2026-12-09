namespace Obligra.Api.Domain.Entities;

// Link a user to a role so one user can hold more than one role.
public sealed class UserRole
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }

    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
