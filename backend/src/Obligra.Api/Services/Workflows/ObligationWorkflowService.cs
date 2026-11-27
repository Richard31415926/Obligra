using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Evidence;
using Obligra.Api.DTOs.Exceptions;
using Obligra.Api.DTOs.Obligations;
using Obligra.Api.Services.Messaging;

namespace Obligra.Api.Services.Workflows;

public sealed class ObligationWorkflowService(
    ObligraDbContext dbContext,
    IAuditService auditService) : IObligationWorkflowService
{
    public async Task ActivateContractAsync(
        Guid contractId,
        Guid actorUserId,
        string approvalNotes,
        CancellationToken cancellationToken)
    {
        var contract = await dbContext.Contracts
            .Include(x => x.Obligations)
            .Include(x => x.Versions)
            .SingleOrDefaultAsync(x => x.Id == contractId, cancellationToken)
            ?? throw new KeyNotFoundException("Contract not found.");

        if (contract.Status is not (ContractStatus.Draft or ContractStatus.PendingApproval))
        {
            throw new InvalidOperationException("Only draft or pending contracts can be activated.");
        }

        if (contract.Obligations.Count == 0)
        {
            throw new InvalidOperationException("Contract cannot be activated without obligations.");
        }

        if (contract.EffectiveDate >= contract.ExpirationDate)
        {
            throw new InvalidOperationException("Invalid effective and expiration dates.");
        }

        contract.Status = ContractStatus.Active;

        foreach (var version in contract.Versions)
        {
            version.IsCurrent = false;
        }

        var nextVersion = contract.Versions.Count == 0 ? 1 : contract.Versions.Max(x => x.VersionNumber) + 1;
        dbContext.ContractVersions.Add(new ContractVersion
        {
            ContractId = contract.Id,
            VersionNumber = nextVersion,
            IsCurrent = true,
            ActivatedByUserId = actorUserId,
            ActivatedAt = DateTimeOffset.UtcNow,
            ChangeSummary = $"Contract activated. {approvalNotes}".Trim(),
            SnapshotJson = "{}"
        });

        foreach (var obligation in contract.Obligations)
        {
            if (obligation.Status == ObligationStatus.Draft)
            {
                obligation.Status = ObligationStatus.Active;
            }

            if (obligation.IsRecurring)
            {
                var initialCycle = BuildInitialCycle(obligation);
                if (initialCycle is not null)
                {
                    dbContext.ObligationCycles.Add(initialCycle);
                }
            }
        }

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ContractActivated,
            "Contract",
            contract.Id,
            new
            {
                contract.Id,
                contract.ContractNumber,
                contract.OwnerUserId,
                ActivatedByUserId = actorUserId,
                ActivatedAt = DateTimeOffset.UtcNow,
                ObligationCount = contract.Obligations.Count
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            AuditActionType.Activate,
            "Contract",
            contractId.ToString(),
            new { approvalNotes },
            cancellationToken);
    }

    public async Task<Obligation> UpdateObligationStatusAsync(
        Guid obligationId,
        UpdateObligationStatusRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var obligation = await dbContext.Obligations
            .Include(x => x.DependencyPredecessors)
                .ThenInclude(x => x.PredecessorObligation)
            .Include(x => x.Cycles)
            .Include(x => x.EvidenceSubmissions)
            .SingleOrDefaultAsync(x => x.Id == obligationId, cancellationToken)
            ?? throw new KeyNotFoundException("Obligation not found.");

        if (obligation.DependencyPredecessors.Any(x =>
                x.IsHardBlock &&
                x.PredecessorObligation.Status != ObligationStatus.Satisfied))
        {
            throw new InvalidOperationException("Obligation is blocked by unresolved dependencies.");
        }

        if (request.Status == ObligationStatus.Satisfied && obligation.RequiresEvidence)
        {
            var hasApprovedEvidence = obligation.EvidenceSubmissions.Any(x => x.ReviewStatus == EvidenceReviewStatus.Approved);
            if (!hasApprovedEvidence)
            {
                throw new InvalidOperationException("Obligation requires approved evidence before being satisfied.");
            }
        }

        if (request.CycleId.HasValue)
        {
            var cycle = obligation.Cycles.SingleOrDefault(x => x.Id == request.CycleId.Value)
                ?? throw new KeyNotFoundException("Obligation cycle not found.");

            cycle.Status = request.Status;
            cycle.ClosedAt = request.Status == ObligationStatus.Satisfied ? DateTimeOffset.UtcNow : null;
            cycle.ClosedByUserId = request.Status == ObligationStatus.Satisfied ? actorUserId : null;
            cycle.RiskScore = ComputeCycleRisk(cycle);
        }

        var previousStatus = obligation.Status;
        obligation.Status = request.Status;

        if (obligation.DueDate is { } dueDate && dueDate < DateOnly.FromDateTime(DateTime.UtcNow) && request.Status != ObligationStatus.Satisfied)
        {
            obligation.Status = ObligationStatus.Overdue;
        }

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ObligationStatusChanged,
            "Obligation",
            obligation.Id,
            new
            {
                obligation.Id,
                obligation.ContractId,
                PreviousStatus = previousStatus,
                CurrentStatus = obligation.Status,
                request.CycleId,
                ChangedByUserId = actorUserId
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            AuditActionType.StatusChange,
            "Obligation",
            obligation.Id.ToString(),
            new { from = previousStatus.ToString(), to = obligation.Status.ToString(), request.Notes },
            cancellationToken);

        return obligation;
    }

    public async Task<ObligationAssignment> AssignObligationAsync(
        Guid obligationId,
        AssignObligationRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var obligation = await dbContext.Obligations
            .SingleOrDefaultAsync(x => x.Id == obligationId, cancellationToken)
            ?? throw new KeyNotFoundException("Obligation not found.");

        var userExists = await dbContext.Users.AnyAsync(x => x.Id == request.AssignedUserId, cancellationToken);
        if (!userExists)
        {
            throw new KeyNotFoundException("Assigned user not found.");
        }

        if (request.IsPrimary)
        {
            obligation.OwnerUserId = request.AssignedUserId;

            var primaryAssignments = await dbContext.ObligationAssignments
                .Where(x => x.ObligationId == obligationId && x.IsPrimary)
                .ToListAsync(cancellationToken);

            foreach (var current in primaryAssignments)
            {
                current.IsPrimary = false;
            }
        }

        var assignment = new ObligationAssignment
        {
            ObligationId = obligationId,
            AssignedUserId = request.AssignedUserId,
            AssignedByUserId = actorUserId,
            AssignmentRole = request.AssignmentRole,
            IsPrimary = request.IsPrimary
        };

        dbContext.ObligationAssignments.Add(assignment);

        dbContext.Notifications.Add(new Notification
        {
            UserId = request.AssignedUserId,
            Type = NotificationType.Assignment,
            Title = "New obligation assignment",
            Message = $"You were assigned to obligation {obligation.Title}.",
            ResourceType = "Obligation",
            ResourceId = obligation.Id.ToString(),
            DueAt = obligation.DueDate?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
        });

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ObligationAssigned,
            "Obligation",
            obligation.Id,
            new
            {
                obligation.Id,
                obligation.ContractId,
                AssignedUserId = request.AssignedUserId,
                AssignedByUserId = actorUserId,
                request.AssignmentRole,
                request.IsPrimary
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            AuditActionType.Assign,
            "Obligation",
            obligationId.ToString(),
            new { request.AssignedUserId, request.IsPrimary, request.AssignmentRole },
            cancellationToken);

        return assignment;
    }

    public async Task<EvidenceSubmission> SubmitEvidenceAsync(
        SubmitEvidenceRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var obligation = await dbContext.Obligations
            .Include(x => x.Cycles)
            .SingleOrDefaultAsync(x => x.Id == request.ObligationId, cancellationToken)
            ?? throw new KeyNotFoundException("Obligation not found.");

        if (!obligation.RequiresEvidence)
        {
            throw new InvalidOperationException("This obligation does not require evidence.");
        }

        var submission = new EvidenceSubmission
        {
            ObligationId = request.ObligationId,
            ObligationCycleId = request.ObligationCycleId,
            SubmittedByUserId = actorUserId,
            Notes = request.Notes,
            EvidenceUri = request.EvidenceUri,
            FileName = request.FileName,
            MimeType = request.MimeType,
            ReviewStatus = EvidenceReviewStatus.Pending,
            CurrentReviewerUserId = obligation.ReviewerUserId
        };

        dbContext.EvidenceSubmissions.Add(submission);
        obligation.Status = ObligationStatus.UnderReview;

        if (request.ObligationCycleId.HasValue)
        {
            var cycle = obligation.Cycles.SingleOrDefault(x => x.Id == request.ObligationCycleId.Value);
            if (cycle is not null)
            {
                cycle.Status = ObligationStatus.UnderReview;
            }
        }

        if (obligation.ReviewerUserId.HasValue)
        {
            dbContext.Notifications.Add(new Notification
            {
                UserId = obligation.ReviewerUserId.Value,
                Type = NotificationType.EvidenceReviewRequest,
                Title = "Evidence review requested",
                Message = $"Evidence submitted for obligation {obligation.Title} requires review.",
                ResourceType = "EvidenceSubmission",
                ResourceId = submission.Id.ToString()
            });
        }

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.EvidenceSubmitted,
            "EvidenceSubmission",
            submission.Id,
            new
            {
                submission.Id,
                submission.ObligationId,
                submission.ObligationCycleId,
                submission.SubmittedByUserId,
                submission.CurrentReviewerUserId,
                submission.FileName
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            AuditActionType.Create,
            "EvidenceSubmission",
            submission.Id.ToString(),
            new { submission.ObligationId, submission.ObligationCycleId, submission.FileName },
            cancellationToken);

        return submission;
    }

    public async Task<EvidenceSubmission> ReviewEvidenceAsync(
        Guid evidenceSubmissionId,
        ReviewEvidenceRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var submission = await dbContext.EvidenceSubmissions
            .Include(x => x.Obligation)
            .Include(x => x.ObligationCycle)
            .SingleOrDefaultAsync(x => x.Id == evidenceSubmissionId, cancellationToken)
            ?? throw new KeyNotFoundException("Evidence submission not found.");

        if (submission.ReviewStatus != EvidenceReviewStatus.Pending)
        {
            throw new InvalidOperationException("Evidence submission is not pending review.");
        }

        submission.ReviewStatus = request.Decision;
        submission.ReviewedAt = DateTimeOffset.UtcNow;
        submission.CurrentReviewerUserId = actorUserId;
        submission.RejectionReason = request.Decision == EvidenceReviewStatus.Rejected ? request.RejectionReason : null;

        dbContext.EvidenceReviews.Add(new EvidenceReview
        {
            EvidenceSubmissionId = submission.Id,
            ReviewerUserId = actorUserId,
            Decision = request.Decision,
            Notes = request.Notes,
            RejectionReason = request.RejectionReason
        });

        if (request.Decision == EvidenceReviewStatus.Approved)
        {
            submission.Obligation.Status = ObligationStatus.Satisfied;
            if (submission.ObligationCycle is not null)
            {
                submission.ObligationCycle.Status = ObligationStatus.Satisfied;
                submission.ObligationCycle.ClosedAt = DateTimeOffset.UtcNow;
                submission.ObligationCycle.ClosedByUserId = actorUserId;
            }
        }
        else
        {
            submission.Obligation.Status = ObligationStatus.Active;
            if (submission.ObligationCycle is not null)
            {
                submission.ObligationCycle.Status = ObligationStatus.Active;
            }

            dbContext.Notifications.Add(new Notification
            {
                UserId = submission.SubmittedByUserId,
                Type = NotificationType.EvidenceRejected,
                Title = "Evidence rejected",
                Message = request.RejectionReason ?? "Evidence requires remediation.",
                ResourceType = "EvidenceSubmission",
                ResourceId = submission.Id.ToString()
            });
        }

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.EvidenceReviewed,
            "EvidenceSubmission",
            submission.Id,
            new
            {
                submission.Id,
                submission.ObligationId,
                submission.ObligationCycleId,
                Decision = request.Decision,
                ReviewerUserId = actorUserId,
                ReviewedAt = submission.ReviewedAt
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            request.Decision == EvidenceReviewStatus.Approved ? AuditActionType.Approve : AuditActionType.Reject,
            "EvidenceSubmission",
            submission.Id.ToString(),
            new { request.Decision, request.Notes, request.RejectionReason },
            cancellationToken);

        return submission;
    }

    public async Task<ExceptionRequest> CreateExceptionRequestAsync(
        CreateExceptionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var obligation = await dbContext.Obligations
            .Include(x => x.Cycles)
            .SingleOrDefaultAsync(x => x.Id == request.ObligationId, cancellationToken)
            ?? throw new KeyNotFoundException("Obligation not found.");

        var effectiveDueDate = request.ObligationCycleId.HasValue
            ? obligation.Cycles.SingleOrDefault(x => x.Id == request.ObligationCycleId)?.DueDate
            : obligation.DueDate;

        if (!effectiveDueDate.HasValue)
        {
            throw new InvalidOperationException("Obligation has no due date to extend or waive.");
        }

        var exceptionRequest = new ExceptionRequest
        {
            ObligationId = request.ObligationId,
            ObligationCycleId = request.ObligationCycleId,
            RequestedByUserId = actorUserId,
            Type = request.Type,
            Status = ExceptionStatus.Pending,
            RequestedDueDate = request.RequestedDueDate,
            OriginalDueDate = effectiveDueDate.Value,
            Justification = request.Justification
        };

        dbContext.ExceptionRequests.Add(exceptionRequest);
        obligation.Status = ObligationStatus.AtRisk;

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ExceptionRequested,
            "ExceptionRequest",
            exceptionRequest.Id,
            new
            {
                exceptionRequest.Id,
                exceptionRequest.ObligationId,
                exceptionRequest.ObligationCycleId,
                exceptionRequest.RequestedByUserId,
                exceptionRequest.Type,
                exceptionRequest.OriginalDueDate,
                exceptionRequest.RequestedDueDate
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            AuditActionType.Create,
            "ExceptionRequest",
            exceptionRequest.Id.ToString(),
            new { request.Type, request.RequestedDueDate, request.Justification },
            cancellationToken);

        return exceptionRequest;
    }

    public async Task<ExceptionRequest> ReviewExceptionRequestAsync(
        Guid exceptionId,
        ReviewExceptionRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var exceptionRequest = await dbContext.ExceptionRequests
            .Include(x => x.Obligation)
            .Include(x => x.ObligationCycle)
            .SingleOrDefaultAsync(x => x.Id == exceptionId, cancellationToken)
            ?? throw new KeyNotFoundException("Exception request not found.");

        if (exceptionRequest.Status != ExceptionStatus.Pending)
        {
            throw new InvalidOperationException("Only pending exception requests can be reviewed.");
        }

        exceptionRequest.Status = request.Decision;
        exceptionRequest.ApproverUserId = actorUserId;
        exceptionRequest.ApprovedAt = DateTimeOffset.UtcNow;
        exceptionRequest.DecisionNotes = request.DecisionNotes;
        exceptionRequest.ExpiresAt = request.ExpiresAt;

        if (request.Decision == ExceptionStatus.Approved)
        {
            if (exceptionRequest.Type == ExceptionType.Extension)
            {
                if (!request.ApprovedDueDate.HasValue)
                {
                    throw new InvalidOperationException("Approved due date is required for extension approvals.");
                }

                exceptionRequest.NewDueDate = request.ApprovedDueDate;

                if (exceptionRequest.ObligationCycle is not null)
                {
                    exceptionRequest.ObligationCycle.DueDate = request.ApprovedDueDate.Value;
                    exceptionRequest.ObligationCycle.Status = ObligationStatus.Active;
                }
                else
                {
                    exceptionRequest.Obligation.DueDate = request.ApprovedDueDate;
                }
            }

            if (exceptionRequest.Type is ExceptionType.TemporaryWaiver or ExceptionType.PermanentWaiver)
            {
                exceptionRequest.Obligation.Status = ObligationStatus.Waived;
                if (exceptionRequest.ObligationCycle is not null)
                {
                    exceptionRequest.ObligationCycle.Status = ObligationStatus.Waived;
                }
            }
        }
        else
        {
            exceptionRequest.Obligation.Status = exceptionRequest.Obligation.DueDate < DateOnly.FromDateTime(DateTime.UtcNow)
                ? ObligationStatus.Overdue
                : ObligationStatus.Active;

            if (exceptionRequest.ObligationCycle is not null)
            {
                exceptionRequest.ObligationCycle.Status = exceptionRequest.ObligationCycle.DueDate < DateOnly.FromDateTime(DateTime.UtcNow)
                    ? ObligationStatus.Overdue
                    : ObligationStatus.Active;
            }
        }

        dbContext.Notifications.Add(new Notification
        {
            UserId = exceptionRequest.RequestedByUserId,
            Type = NotificationType.ExceptionDecision,
            Title = "Exception request reviewed",
            Message = $"Exception request was {request.Decision}.",
            ResourceType = "ExceptionRequest",
            ResourceId = exceptionRequest.Id.ToString()
        });

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ExceptionReviewed,
            "ExceptionRequest",
            exceptionRequest.Id,
            new
            {
                exceptionRequest.Id,
                exceptionRequest.ObligationId,
                Decision = request.Decision,
                ApproverUserId = actorUserId,
                exceptionRequest.NewDueDate,
                exceptionRequest.ExpiresAt
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            actorUserId,
            request.Decision == ExceptionStatus.Approved ? AuditActionType.Approve : AuditActionType.Reject,
            "ExceptionRequest",
            exceptionRequest.Id.ToString(),
            new { request.Decision, request.DecisionNotes, request.ApprovedDueDate },
            cancellationToken);

        return exceptionRequest;
    }

    public async Task<int> GenerateRecurringCyclesAsync(DateOnly throughDate, CancellationToken cancellationToken)
    {
        var recurringObligations = await dbContext.Obligations
            .Include(x => x.Cycles)
            .Where(x => x.IsRecurring && x.Status != ObligationStatus.Closed)
            .ToListAsync(cancellationToken);

        var created = 0;

        foreach (var obligation in recurringObligations)
        {
            var createdForObligation = 0;
            var cursor = obligation.Cycles.OrderByDescending(x => x.PeriodEnd).FirstOrDefault()?.PeriodEnd
                ?? obligation.StartDate
                ?? obligation.DueDate
                ?? DateOnly.FromDateTime(DateTime.UtcNow);

            while (cursor < throughDate)
            {
                var (start, end, dueDate, label) = GetNextCycle(obligation, cursor);
                cursor = end;

                var exists = obligation.Cycles.Any(x => x.PeriodStart == start && x.PeriodEnd == end);
                if (exists)
                {
                    continue;
                }

                dbContext.ObligationCycles.Add(new ObligationCycle
                {
                    ObligationId = obligation.Id,
                    CycleLabel = label,
                    PeriodStart = start,
                    PeriodEnd = end,
                    DueDate = dueDate,
                    Status = ObligationStatus.Active,
                    RiskScore = 0
                });

                created++;
                createdForObligation++;
            }

            if (createdForObligation > 0)
            {
                dbContext.EnqueueIntegrationEvent(
                    IntegrationEventTypes.RecurringCyclesGenerated,
                    "Obligation",
                    obligation.Id,
                    new
                    {
                        obligation.Id,
                        obligation.ContractId,
                        ThroughDate = throughDate,
                        CreatedCount = createdForObligation
                    });
            }
        }

        if (created > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private static decimal ComputeCycleRisk(ObligationCycle cycle)
    {
        var daysOverdue = DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - cycle.DueDate.DayNumber;
        if (daysOverdue <= 0)
        {
            return 0;
        }

        return Math.Min(100, daysOverdue * 2);
    }

    private static ObligationCycle? BuildInitialCycle(Obligation obligation)
    {
        if (obligation.Cycles.Count > 0)
        {
            return null;
        }

        var start = obligation.StartDate ?? obligation.DueDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var (_, periodEnd, dueDate, label) = GetNextCycle(obligation, start.AddDays(-1));

        return new ObligationCycle
        {
            Obligation = obligation,
            ObligationId = obligation.Id,
            CycleLabel = label,
            PeriodStart = start,
            PeriodEnd = periodEnd,
            DueDate = dueDate,
            Status = ObligationStatus.Active,
            RiskScore = 0
        };
    }

    private static (DateOnly Start, DateOnly End, DateOnly DueDate, string Label) GetNextCycle(Obligation obligation, DateOnly cursor)
    {
        var frequency = ParseFrequency(obligation.RecurrenceRule);
        var start = cursor.AddDays(1);

        DateOnly end;
        switch (frequency)
        {
            case "QUARTERLY":
                end = start.AddMonths(3).AddDays(-1);
                break;
            case "ANNUAL":
                end = start.AddYears(1).AddDays(-1);
                break;
            default:
                end = start.AddMonths(1).AddDays(-1);
                break;
        }

        var dueDate = end;
        var label = $"{start:yyyy-MM-dd} - {end:yyyy-MM-dd}";
        return (start, end, dueDate, label);
    }

    private static string ParseFrequency(string? rule)
    {
        if (string.IsNullOrWhiteSpace(rule))
        {
            return "MONTHLY";
        }

        if (rule.Contains("FREQ=QUARTERLY", StringComparison.OrdinalIgnoreCase))
        {
            return "QUARTERLY";
        }

        if (rule.Contains("FREQ=YEARLY", StringComparison.OrdinalIgnoreCase) ||
            rule.Contains("FREQ=ANNUAL", StringComparison.OrdinalIgnoreCase))
        {
            return "ANNUAL";
        }

        return "MONTHLY";
    }
}
