namespace Obligra.Api.DTOs.Auth;

// Accept the credentials for sign-in without mixing them with profile data.
public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
