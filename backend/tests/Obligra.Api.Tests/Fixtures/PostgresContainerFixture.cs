using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;

namespace Obligra.Api.Tests.Fixtures;

public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly string? _externalConnectionString;
    private readonly PostgreSqlTestcontainer? _postgresContainer;

    public PostgresContainerFixture()
    {
        _externalConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");

        if (string.IsNullOrWhiteSpace(_externalConnectionString))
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
    }

    public string ConnectionString =>
        _externalConnectionString
        ?? _postgresContainer?.ConnectionString
        ?? throw new InvalidOperationException("No PostgreSQL connection string is available for integration tests.");

    public bool IsAvailable { get; private set; } = true;
    public string? UnavailableReason { get; private set; }

    public async Task InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(_externalConnectionString))
        {
            IsAvailable = true;
            return;
        }

        try
        {
            await _postgresContainer!.StartAsync();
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
        if (IsAvailable && _postgresContainer is not null)
        {
            await _postgresContainer.DisposeAsync();
        }
    }
}
