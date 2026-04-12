namespace Obligra.Api.DTOs.Auth;

public sealed class AuthResponse
{
    public required string AccessToken { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public required AuthUserDto User { get; init; }
}
