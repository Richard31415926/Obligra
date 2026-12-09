using Obligra.Api.Domain.Entities;
using Obligra.Api.DTOs.Evidence;
using Obligra.Api.DTOs.Exceptions;
using Obligra.Api.DTOs.Obligations;

namespace Obligra.Api.Services.Workflows;

// Expose workflow commands without placing transition rules in controllers.
public interface IObligationWorkflowService
{
    Task ActivateContractAsync(Guid contractId, Guid actorUserId, string approvalNotes, CancellationToken cancellationToken);
    Task<Obligation> UpdateObligationStatusAsync(Guid obligationId, UpdateObligationStatusRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<ObligationAssignment> AssignObligationAsync(Guid obligationId, AssignObligationRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<EvidenceSubmission> SubmitEvidenceAsync(SubmitEvidenceRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<EvidenceSubmission> ReviewEvidenceAsync(Guid evidenceSubmissionId, ReviewEvidenceRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<ExceptionRequest> CreateExceptionRequestAsync(CreateExceptionRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<ExceptionRequest> ReviewExceptionRequestAsync(Guid exceptionId, ReviewExceptionRequest request, Guid actorUserId, CancellationToken cancellationToken);
    Task<int> GenerateRecurringCyclesAsync(DateOnly throughDate, CancellationToken cancellationToken);
}
