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
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users
            .Include(x => x.UserRoles)
                .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.Email == email && x.DeletedAt == null, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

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
        var tokenHash = HashToken(request.RefreshToken);

        var storedToken = await dbContext.RefreshTokens
            .Include(x => x.User)
                .ThenInclude(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        if (!storedToken.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token has expired or was revoked.");
        }

        storedToken.RevokedAt = DateTimeOffset.UtcNow;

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

        if (storedToken is null)
        {
            return;
        }

        storedToken.RevokedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<string[]> ResolvePermissionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var roleNames = await dbContext.UserRoles
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.Name)
            .ToArrayAsync(cancellationToken);

        var permissions = await dbContext.RolePermissions
            .Where(x => roleNames.Contains(x.Role.Name))
            .Select(x => x.Permission.Code)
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

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: accessExpiry.UtcDateTime,
            signingCredentials: signingCredentials);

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
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }
}
