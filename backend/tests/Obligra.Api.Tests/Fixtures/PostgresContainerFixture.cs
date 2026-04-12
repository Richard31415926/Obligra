using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;

namespace Obligra.Api.Tests.Fixtures;

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly PostgreSqlTestcontainer _postgresContainer;

    public PostgresContainerFixture()
    {
        _postgresContainer = new TestcontainersBuilder<PostgreSqlTestcontainer>()
            .WithDatabase(new PostgreSqlTestcontainerConfiguration
            {
                Database = "obligra_test",
                Username = "obligra",
                Password = "obligra"
            })
            .WithImage("postgres:17-alpine")
            .Build();
    }

    public string ConnectionString => _postgresContainer.ConnectionString;
    public bool IsAvailable { get; private set; } = true;
    public string? UnavailableReason { get; private set; }

    public async Task InitializeAsync()
    {
        try
        {
            await _postgresContainer.StartAsync();
            IsAvailable = true;
        }
        catch (Exception ex)
        {
            IsAvailable = false;
            UnavailableReason = $"PostgreSQL Testcontainer unavailable in this environment: {ex.Message}";
        }
    }

    public async Task DisposeAsync()
    {
        if (IsAvailable)
        {
            await _postgresContainer.DisposeAsync();
        }
    }
}
