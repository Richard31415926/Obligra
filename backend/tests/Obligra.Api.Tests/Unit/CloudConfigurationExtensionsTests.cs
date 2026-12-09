using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Obligra.Api.Extensions;
using StackExchange.Redis;

namespace Obligra.Api.Tests.Unit;

// Verify how deployment settings translate into provider connection strings.
public sealed class CloudConfigurationExtensionsTests
{
    [Fact]
    public void AddCloudConnectionStrings_ShouldComposeAwsRuntimeConnections()
    {
        var configuration = new ConfigurationManager();
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DB_HOST"] = "database.internal",
            ["DB_PORT"] = "5432",
            ["DB_NAME"] = "obligra",
            ["DB_USERNAME"] = "obligra_admin",
            ["DB_PASSWORD"] = "password-with;delimiter",
            ["DB_SSL"] = "true",
            ["REDIS_HOST"] = "cache.internal",
            ["REDIS_PORT"] = "6379",
            ["REDIS_PASSWORD"] = "cache-secret",
            ["REDIS_SSL"] = "true"
        });

        configuration.AddCloudConnectionStrings();

        var postgres = new NpgsqlConnectionStringBuilder(
            configuration.GetConnectionString("Postgres"));
        postgres.Host.Should().Be("database.internal");
        postgres.Password.Should().Be("password-with;delimiter");
        postgres.SslMode.Should().Be(SslMode.Require);

        var redis = ConfigurationOptions.Parse(
            configuration.GetConnectionString("Redis")!);
        redis.EndPoints.Should().ContainSingle();
        redis.Password.Should().Be("cache-secret");
        redis.Ssl.Should().BeTrue();
    }
}

