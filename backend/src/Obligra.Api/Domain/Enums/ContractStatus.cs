namespace Obligra.Api.Domain.Enums;

// Distinguish draft and review states from the active contract lifecycle.
public enum ContractStatus
{
    Draft = 1,
    PendingApproval = 2,
    Active = 3,
    Suspended = 4,
    Expired = 5,
    Terminated = 6,
    Archived = 7
}
