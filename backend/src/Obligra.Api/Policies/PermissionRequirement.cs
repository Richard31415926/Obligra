using Microsoft.AspNetCore.Authorization;

namespace Obligra.Api.Policies;

// Name the capability that the ASP.NET Core authorization handler must verify.
public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
