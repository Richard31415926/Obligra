namespace Obligra.Api.DTOs.Auth;

// Carry the opaque token used by refresh and logout requests.
public sealed class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
