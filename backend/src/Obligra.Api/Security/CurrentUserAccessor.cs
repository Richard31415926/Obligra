using System.Security.Claims;

namespace Obligra.Api.Security;

// Read the caller's identity and roles from the authenticated request principal.
public interface ICurrentUserAccessor
{
    Guid? UserId { get; }
    string Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<string> Permissions { get; }
}

public sealed class CurrentUserAccessor(IHttpContextAccessor httpContextAccessor) : ICurrentUserAccessor
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var value = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string Email => User?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public IReadOnlyCollection<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray() ?? [];

    public IReadOnlyCollection<string> Permissions =>
        User?.FindAll("permission").Select(x => x.Value).ToArray() ?? [];
}
