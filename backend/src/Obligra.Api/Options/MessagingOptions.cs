namespace Obligra.Api.Options;

// Configure transport selection and the outbox worker's batch, lease and retry behavior.
public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    public bool Enabled { get; set; } = true;
    public string Transport { get; set; } = "Logging";
    public string TopicName { get; set; } = "obligra-domain-events";
    public string? ConnectionString { get; set; }
    public string? FullyQualifiedNamespace { get; set; }
    public string Region { get; set; } = "ap-southeast-2";
    public string? QueueUrl { get; set; }
    public string? ServiceUrl { get; set; }
    public int BatchSize { get; set; } = 20;
    public int PollIntervalSeconds { get; set; } = 5;
    public int LockSeconds { get; set; } = 60;
    public int MaxAttempts { get; set; } = 8;
    public int BacklogWarningThreshold { get; set; } = 100;
}
