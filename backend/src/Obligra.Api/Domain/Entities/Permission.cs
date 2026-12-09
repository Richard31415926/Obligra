namespace Obligra.Api.Domain.Entities;

// Define a capability used by backend authorization policies.
public sealed class Permission : EntityBase
{
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
