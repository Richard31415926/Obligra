using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Obligra.Api.DTOs.Auth;
using Obligra.Api.Tests.Fixtures;

namespace Obligra.Api.Tests.Integration;

// Exercise the running API through HTTP with real dependency wiring.
public sealed class ApiSmokeTests : IClassFixture<PostgresContainerFixture>
{
    private readonly PostgresContainerFixture _fixture;
    private readonly WebApplicationFactory<Program> _factory;

    public ApiSmokeTests(PostgresContainerFixture fixture)
    {
        _fixture = fixture;
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, config) =>
                {
                    var values = new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Postgres"] = fixture.ConnectionString,
                        ["ConnectionStrings:Redis"] = Environment.GetEnvironmentVariable("ConnectionStrings__Redis") ?? "localhost:6379",
                        ["Seed:RunOnStartup"] = "true",
                        ["Messaging:Enabled"] = "false",
                        ["Jwt:SigningKey"] = "integration-test-signing-key-insecure-but-long"
                    };

                    config.AddInMemoryCollection(values);
                });
            });
    }

    [Fact]
    public async Task Invite_RequiresAdmin_AndCanOnlyBeRedeemedOnce()
    {
        if (!_fixture.IsAvailable) return;

        var client = _factory.CreateClient();
        var email = $"invite-{Guid.NewGuid():N}@example.test";
        var request = new { email, role = "READ_ONLY_AUDITOR" };
        var anonymous = await client.PostAsJsonAsync("/api/invitations", request);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var admin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "admin@obligra.demo", Password = "Obligra!2026"
        });
        admin.EnsureSuccessStatusCode();
        var session = await admin.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session!.AccessToken);
        var issue = await client.PostAsJsonAsync("/api/invitations", request);
        issue.EnsureSuccessStatusCode();
        var link = await issue.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        client.DefaultRequestHeaders.Authorization = null;

        var claim = new { token = link!["token"], fullName = "Invite Test", password = Guid.NewGuid().ToString("N") };
        (await client.PostAsJsonAsync("/api/invitations/accept", claim)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/api/invitations/accept", claim)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = claim.password });
        login.EnsureSuccessStatusCode();
        var invitee = await login.Content.ReadFromJsonAsync<AuthResponse>();
        invitee!.User.Roles.Should().Equal("READ_ONLY_AUDITOR");
    }

    [Fact]
    public async Task Health_ShouldReturnOk()
    {
        if (!_fixture.IsAvailable)
        {
            return;
        }

        var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_Then_GetContracts_ShouldSucceed()
    {
        if (!_fixture.IsAvailable)
        {
            return;
        }

        var client = _factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "admin@obligra.demo",
            Password = "Obligra!2026"
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var contractsResponse = await client.GetAsync("/api/contracts?page=1&pageSize=10");
        contractsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
