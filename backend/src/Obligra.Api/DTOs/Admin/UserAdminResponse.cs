namespace Obligra.Api.DTOs.Admin;

// Return account and role metadata for administration, never a password hash.
public sealed class UserAdminResponse
{
    public required Guid Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string Department { get; init; }
    public required bool IsActive { get; init; }
    public required DateTimeOffset? LastLoginAt { get; init; }
    public required IReadOnlyCollection<string> Roles { get; init; }
}
