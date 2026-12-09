using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Options;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Messaging;

// Adapt persisted integration events to the SQS transport.
public sealed class AwsSqsMessagePublisher(
    IAmazonSQS sqs,
    IOptions<MessagingOptions> options) : IMessageBusPublisher
{
    private readonly string _queueUrl = options.Value.QueueUrl
        ?? throw new InvalidOperationException("Messaging QueueUrl is required for AWS SQS.");

    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var request = new SendMessageRequest
        {
            QueueUrl = _queueUrl,
            MessageBody = message.PayloadJson,
            MessageAttributes = new Dictionary<string, MessageAttributeValue>
            {
                ["eventType"] = StringAttribute(message.EventType),
                ["messageId"] = StringAttribute(message.Id.ToString()),
                ["correlationId"] = StringAttribute(message.CorrelationId),
                ["aggregateType"] = StringAttribute(message.AggregateType),
                ["aggregateId"] = StringAttribute(message.AggregateId),
                ["schemaVersion"] = StringAttribute("1")
            }
        };

        await sqs.SendMessageAsync(request, cancellationToken);
    }

    private static MessageAttributeValue StringAttribute(string value) => new()
    {
        DataType = "String",
        StringValue = value
    };
}

