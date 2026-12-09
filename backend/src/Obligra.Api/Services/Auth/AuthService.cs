using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Auth;
using Obligra.Api.Options;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Services.Auth;

public sealed class AuthService(
    ObligraDbContext dbContext,
    IOptions<JwtOptions> jwtOptions,
    IAuditService auditService) : IAuthService
{
    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        // Match sign-in against the canonical email rather than treating whitespace or casing as a separate account.
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Email == email && x.DeletedAt == null, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        // Use the same failure for inactive accounts and incorrect passwords.
        if (!user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        user.LastLoginAt = DateTimeOffset.UtcNow;

        var permissions = await ResolvePermissionsAsync(user.Id, cancellationToken);
        var tokens = BuildTokens(user, permissions, ipAddress);

        await auditService.WriteAsync(
            user.Id,
            AuditActionType.Login,
            "User",
            user.Id.ToString(),
            new { email = user.Email },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return tokens;
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshRequest request,
        string ipAddress,
        CancellationToken cancellationToken)
    {
        // Look up a refresh token by digest rather than storing its bearer value.
        var tokenHash = HashToken(request.RefreshToken);

        var storedToken = await dbContext.RefreshTokens
            .Include(x => x.User)
                .ThenInclude(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        // A refresh token alone is not enough once its account is disabled or deleted.
        if (!storedToken.IsActive || !storedToken.User.IsActive || storedToken.User.DeletedAt is not null)
        {
            throw new UnauthorizedAccessException("Refresh token has expired or was revoked.");
        }

        // Rotate refresh tokens by revoking the previous token and linking it to its replacement.
        storedToken.RevokedAt = DateTimeOffset.UtcNow;

        // Resolve the current permissions again instead of copying the claims from the old access token.
        var permissions = await ResolvePermissionsAsync(storedToken.UserId, cancellationToken);
        var authResponse = BuildTokens(storedToken.User, permissions, ipAddress);
        storedToken.ReplacedByTokenHash = HashToken(authResponse.RefreshToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return authResponse;
    }

    public async Task<UserProfileResponse> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .SingleAsync(x => x.Id == userId, cancellationToken);

        var permissions = await ResolvePermissionsAsync(userId, cancellationToken);
        return new UserProfileResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Department = user.Department,
            Roles = user.UserRoles.Select(x => x.Role.Name).ToArray(),
            Permissions = permissions
        };
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var storedToken = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

        // Keep logout idempotent when the token has already been removed or was never stored.
        if (storedToken is null)
        {
            return;
        }

        storedToken.RevokedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string[]> ResolvePermissionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Flatten the role-to-permission joins and remove duplicates when multiple roles grant the same capability.
        var permissions = await dbContext.UserRoles
            .Where(x => x.UserId == userId)
            .SelectMany(x => x.Role.RolePermissions.Select(rp => rp.Permission.Code))
            .Distinct()
            .ToArrayAsync(cancellationToken);

        return permissions;
    }

    private AuthResponse BuildTokens(User user, IReadOnlyCollection<string> permissions, string ipAddress)
    {
        var options = jwtOptions.Value;
        var now = DateTimeOffset.UtcNow;
        var accessExpiry = now.AddMinutes(options.AccessTokenMinutes);
        var refreshExpiry = now.AddDays(options.RefreshTokenDays);

        var roleNames = user.UserRoles.Select(x => x.Role.Name).ToArray();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName)
        };

        claims.AddRange(roleNames.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));

        // The API signs access tokens with server-side material; the browser receives the token, not the signing key.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessExpiry.UtcDateTime,
            signingCredentials: signingCredentials);

        // Access tokens carry signed claims; refresh tokens are opaque random values.
        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            ExpiresAt = refreshExpiry,
            CreatedByIp = ipAddress
        });

        return new AuthResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = accessExpiry,
            User = new AuthUserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Department = user.Department,
                Roles = roleNames,
                Permissions = permissions.ToArray()
            }
        };
    }

    private static string HashToken(string token)
    {
        // Hash high-entropy refresh tokens for lookup; account passwords use the separate BCrypt check.
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }
}
