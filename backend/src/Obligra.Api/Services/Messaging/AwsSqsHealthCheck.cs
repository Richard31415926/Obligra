using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Messaging;

// Include the configured SQS queue in the API readiness signal when SQS is selected.
public sealed class AwsSqsHealthCheck(
    IAmazonSQS sqs,
    IOptions<MessagingOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.Value.QueueUrl))
        {
            return HealthCheckResult.Unhealthy("AWS SQS queue URL is not configured.");
        }

        try
        {
            await sqs.GetQueueAttributesAsync(new GetQueueAttributesRequest
            {
                QueueUrl = options.Value.QueueUrl,
                AttributeNames = [QueueAttributeName.QueueArn]
            }, cancellationToken);
            return HealthCheckResult.Healthy("AWS SQS queue is reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("AWS SQS queue is not reachable.", exception);
        }
    }
}

