using Microsoft.Extensions.Options;
using Obligra.Api.Options;
using Obligra.Api.Security;

namespace Obligra.Api.Tests.Unit;

public sealed class AccountInvitationTests
{
    private readonly AccountInvitation _codec = new(Options.Create(new JwtOptions
    {
        SigningKey = "local-test-key-not-used-for-live-invitations"
    }));
    private readonly DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Invitation_BindsEmailAndRole_AndExpires()
    {
        var token = _codec.Issue("recipient@example.test", "READ_ONLY_AUDITOR", _now);
        var grant = _codec.Read(token, _now.AddHours(23));
        Assert.NotNull(grant);
        Assert.Equal("recipient@example.test", grant.Email);
        Assert.Equal("READ_ONLY_AUDITOR", grant.Role);
        Assert.Null(_codec.Read(token, _now.AddHours(24)));
    }

    [Fact]
    public void Invitation_RejectsChangesAndPlatformAdminRole()
    {
        var token = _codec.Issue("recipient@example.test", "READ_ONLY_AUDITOR", _now);
        var tampered = (token[0] == 'A' ? "B" : "A") + token[1..];
        Assert.Null(_codec.Read(tampered, _now));
        Assert.Null(_codec.Read(_codec.Issue("recipient@example.test", "PLATFORM_ADMIN", _now), _now));
        Assert.Null(_codec.Read(new string('a', 1025), _now));
    }
}
