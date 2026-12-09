namespace Obligra.Api.Domain.Enums;

// Classify operational alerts independently from their read state.
public enum NotificationType
{
    DueSoon = 1,
    Overdue = 2,
    EvidenceReviewRequest = 3,
    EvidenceRejected = 4,
    RenewalNotice = 5,
    RiskEscalation = 6,
    ExceptionDecision = 7,
    Assignment = 8
}
