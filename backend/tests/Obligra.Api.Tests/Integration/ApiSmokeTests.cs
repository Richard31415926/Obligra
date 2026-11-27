using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Obligra.Api.DTOs.Auth;
using Obligra.Api.Tests.Fixtures;

namespace Obligra.Api.Tests.Integration;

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

        var loginResponseBody = await loginResponse.Content.ReadAsStringAsync();
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK, $"login response body: {loginResponseBody}");
        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        auth.Should().NotBeNull();

        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var contractsResponse = await client.GetAsync("/api/contracts?page=1&pageSize=10");
        contractsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
