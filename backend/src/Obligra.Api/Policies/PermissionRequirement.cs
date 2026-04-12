using Microsoft.AspNetCore.Authorization;

namespace Obligra.Api.Policies;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
