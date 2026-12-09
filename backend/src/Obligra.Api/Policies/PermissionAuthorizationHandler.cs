using Microsoft.AspNetCore.Authorization;

namespace Obligra.Api.Policies;

// Satisfy a policy only when the authenticated principal carries that permission claim.
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var hasPermission = context.User.Claims
            .Any(claim => claim.Type == "permission" && claim.Value == requirement.Permission);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
