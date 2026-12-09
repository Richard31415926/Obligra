namespace Obligra.Api.Domain.Enums;

// Represent negotiation progress independently of the notice deadline.
public enum RenewalNegotiationStatus
{
    NotStarted = 1,
    Planned = 2,
    InNegotiation = 3,
    Renewed = 4,
    Terminated = 5,
    Escalated = 6
}
