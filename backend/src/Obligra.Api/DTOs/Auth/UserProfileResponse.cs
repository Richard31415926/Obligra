namespace Obligra.Api.DTOs.Auth;

// Return the caller's account and access information without issuing new tokens.
public sealed class UserProfileResponse
{
    public required Guid Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string Department { get; init; }
    public required IReadOnlyCollection<string> Roles { get; init; }
    public required IReadOnlyCollection<string> Permissions { get; init; }
}
