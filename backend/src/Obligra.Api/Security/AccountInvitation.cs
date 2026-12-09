using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Obligra.Api.Options;

namespace Obligra.Api.Security;

public sealed record InvitationGrant(string Email, string Role, long ExpiresAt, string Nonce);

public sealed class AccountInvitation(IOptions<JwtOptions> options)
{
    // Keep invitations cryptographically distinct from access and refresh tokens.
    private byte[] Key => HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.SigningKey), "obligra/invitation/v1"u8);

    public static bool AllowsRole(string role) => role is "READ_ONLY_AUDITOR" or "OBLIGATION_OWNER"
        or "CONTRACT_OWNER" or "REVIEWER" or "LEGAL_MANAGER" or "PROCUREMENT_MANAGER";

    public string Issue(string email, string role, DateTimeOffset now)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new InvitationGrant(
            email, role, now.AddHours(24).ToUnixTimeSeconds(), Guid.NewGuid().ToString("N")));
        return WebEncoders.Base64UrlEncode(bytes) + "." + WebEncoders.Base64UrlEncode(HMACSHA256.HashData(Key, bytes));
    }

    public InvitationGrant? Read(string token, DateTimeOffset now)
    {
        if (token.Length is < 32 or > 1024) return null;
        var parts = token.Split('.', 3);
        if (parts.Length != 2) return null;

        try
        {
            var bytes = WebEncoders.Base64UrlDecode(parts[0]);
            var signature = WebEncoders.Base64UrlDecode(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(Key, bytes))) return null;

            var grant = JsonSerializer.Deserialize<InvitationGrant>(bytes);
            return grant is not null && AllowsRole(grant.Role) && grant.ExpiresAt > now.ToUnixTimeSeconds()
                ? grant
                : null;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or JsonException)
        {
            return null;
        }
    }
}
