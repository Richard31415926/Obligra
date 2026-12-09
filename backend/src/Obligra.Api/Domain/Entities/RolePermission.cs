namespace Obligra.Api.Domain.Entities;

// Map a role to a capability without duplicating permission definitions.
public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }

    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}
