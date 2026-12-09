namespace Obligra.Api.Domain.Enums;

// Track the disposition of a service-credit event independently of severity.
public enum ServiceCreditStatus
{
    Open = 1,
    Investigating = 2,
    Credited = 3,
    Disputed = 4,
    Closed = 5
}
