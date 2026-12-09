namespace Obligra.Api.Domain.Enums;

// Classify audit events by the action performed, not by the resource type.
public enum AuditActionType
{
    Create = 1,
    Update = 2,
    Delete = 3,
    StatusChange = 4,
    Approve = 5,
    Reject = 6,
    Login = 7,
    Assign = 8,
    Review = 9,
    Activate = 10,
    System = 11
}
