using Npgsql;
using StackExchange.Redis;

namespace Obligra.Api.Extensions;

// Build provider connection strings from separate deployment variables when those variables are supplied.
public static class CloudConfigurationExtensions
{
    public static void AddCloudConnectionStrings(this ConfigurationManager configuration)
    {
        var databaseHost = configuration["DB_HOST"];
        if (!string.IsNullOrWhiteSpace(databaseHost))
        {
            var postgres = new NpgsqlConnectionStringBuilder
            {
                Host = databaseHost,
                Port = ReadPort(configuration["DB_PORT"], 5432),
                Database = configuration["DB_NAME"] ?? "obligra",
                Username = configuration["DB_USERNAME"],
                Password = configuration["DB_PASSWORD"],
                SslMode = ReadBoolean(configuration["DB_SSL"]) ? SslMode.Require : SslMode.Disable,
                Pooling = true,
                MinPoolSize = 1,
                MaxPoolSize = 80,
                ConnectionIdleLifetime = 300
            };
            configuration["ConnectionStrings:Postgres"] = postgres.ConnectionString;
        }

        var redisHost = configuration["REDIS_HOST"];
        if (!string.IsNullOrWhiteSpace(redisHost))
        {
            var redis = new ConfigurationOptions
            {
                Ssl = ReadBoolean(configuration["REDIS_SSL"]),
                Password = configuration["REDIS_PASSWORD"],
                AbortOnConnectFail = false,
                ConnectRetry = 3,
                ConnectTimeout = 5000
            };
            redis.EndPoints.Add(redisHost, ReadPort(configuration["REDIS_PORT"], 6379));
            configuration["ConnectionStrings:Redis"] = redis.ToString(includePassword: true);
        }
    }

    private static int ReadPort(string? value, int fallback) =>
        int.TryParse(value, out var port) ? port : fallback;

    private static bool ReadBoolean(string? value) =>
        bool.TryParse(value, out var result) && result;
}
