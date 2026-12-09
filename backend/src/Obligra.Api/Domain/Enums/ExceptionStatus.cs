namespace Obligra.Api.Domain.Enums;

// Track the review state of a request separately from its obligation.
public enum ExceptionStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Expired = 4,
    Revoked = 5
}
