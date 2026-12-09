using Testcontainers.PostgreSql;

namespace Obligra.Api.Tests.Fixtures;

// Provide a disposable PostgreSQL instance for tests that exercise real database behavior.
public sealed class PostgresContainerFixture : IAsyncLifetime
{
    private readonly string? _externalConnectionString;
    private readonly PostgreSqlContainer? _postgresContainer;

    public PostgresContainerFixture()
    {
        _externalConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");

        if (string.IsNullOrWhiteSpace(_externalConnectionString))
        {
            _postgresContainer = new PostgreSqlBuilder("postgres:17-alpine")
                .WithDatabase("obligra_test")
                .WithUsername("obligra")
                .WithPassword("obligra")
                .Build();
        }
    }

    public string ConnectionString =>
        _externalConnectionString
        ?? _postgresContainer?.GetConnectionString()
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
