namespace Obligra.Api.Services.Messaging;

// Centralize the event names emitted by workflow operations.
public static class IntegrationEventTypes
{
    public const string ContractCreated = "contract.created.v1";
    public const string ContractUpdated = "contract.updated.v1";
    public const string ContractActivated = "contract.activated.v1";
    public const string ObligationStatusChanged = "obligation.status-changed.v1";
    public const string ObligationAssigned = "obligation.assigned.v1";
    public const string EvidenceSubmitted = "evidence.submitted.v1";
    public const string EvidenceReviewed = "evidence.reviewed.v1";
    public const string ExceptionRequested = "exception.requested.v1";
    public const string ExceptionReviewed = "exception.reviewed.v1";
    public const string RecurringCyclesGenerated = "obligation-cycles.generated.v1";
    public const string RenewalUpdated = "renewal.updated.v1";
    public const string RenewalReviewed = "renewal.reviewed.v1";
}
