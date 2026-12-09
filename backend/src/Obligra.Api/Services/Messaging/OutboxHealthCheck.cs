using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Messaging;

// Expose outbox operational state through the configured health check.
public sealed class OutboxHealthCheck(
    IServiceScopeFactory scopeFactory,
    IOptions<MessagingOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObligraDbContext>();

        var pending = await dbContext.OutboxMessages.CountAsync(
            x => x.Status == OutboxMessageStatus.Pending ||
                 x.Status == OutboxMessageStatus.Failed ||
                 x.Status == OutboxMessageStatus.Processing,
            cancellationToken);
        var deadLettered = await dbContext.OutboxMessages.CountAsync(
            x => x.Status == OutboxMessageStatus.DeadLettered,
            cancellationToken);

        var data = new Dictionary<string, object>
        {
            ["pending"] = pending,
            ["deadLettered"] = deadLettered,
            ["transport"] = options.Value.Transport
        };

        if (deadLettered > 0 || pending > options.Value.BacklogWarningThreshold)
        {
            return HealthCheckResult.Degraded("Outbox backlog requires attention.", data: data);
        }

        return HealthCheckResult.Healthy("Outbox is within operational thresholds.", data);
    }
}
