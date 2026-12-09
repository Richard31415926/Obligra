namespace Obligra.Api.Domain.Enums;

// Represent lifecycle states used by the workflow and operational views.
public enum ObligationStatus
{
    Draft = 1,
    Active = 2,
    InProgress = 3,
    AwaitingEvidence = 4,
    UnderReview = 5,
    Satisfied = 6,
    Overdue = 7,
    AtRisk = 8,
    Breached = 9,
    Waived = 10,
    Closed = 11
}
