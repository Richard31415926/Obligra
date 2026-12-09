using Obligra.Api.DTOs.Auth;

namespace Obligra.Api.Services.Auth;

// Separate credential checking, token rotation and profile queries from the controller.
public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, string ipAddress, CancellationToken cancellationToken);
    Task<UserProfileResponse> GetProfileAsync(Guid userId, CancellationToken cancellationToken);
    Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
}
