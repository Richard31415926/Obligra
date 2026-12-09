namespace Obligra.Api.DTOs.Auth;

// Return the access and refresh tokens with expiry and the caller's UI profile.
public sealed class AuthResponse
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required AuthUserDto User { get; init; }
}
