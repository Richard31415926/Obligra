using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Describe the ongoing commitment; recurring occurrences are stored separately as cycles.
public sealed class Obligation : EntityBase
{
    public Guid ContractId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ObligationCategory Category { get; set; }
    public ObligationStatus Status { get; set; } = ObligationStatus.Draft;
    public Guid OwnerUserId { get; set; }
    public Guid? ReviewerUserId { get; set; }
    public bool RequiresEvidence { get; set; }
    public bool IsRecurring { get; set; }
    public string? RecurrenceRule { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int SeverityScore { get; set; } = 50;
    public int ImpactScore { get; set; } = 50;
    public string? FailureImpact { get; set; }
    public string? SuccessCriteria { get; set; }

    public Contract Contract { get; set; } = null!;
    public User OwnerUser { get; set; } = null!;
    public User? ReviewerUser { get; set; }

    public ICollection<ObligationDependency> DependencyPredecessors { get; set; } = new List<ObligationDependency>();
    public ICollection<ObligationDependency> DependencyDependents { get; set; } = new List<ObligationDependency>();
    public ICollection<ObligationAssignment> Assignments { get; set; } = new List<ObligationAssignment>();
    public ICollection<ObligationCycle> Cycles { get; set; } = new List<ObligationCycle>();
    public ICollection<EvidenceSubmission> EvidenceSubmissions { get; set; } = new List<EvidenceSubmission>();
    public ICollection<ExceptionRequest> ExceptionRequests { get; set; } = new List<ExceptionRequest>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<ServiceCreditEvent> ServiceCreditEvents { get; set; } = new List<ServiceCreditEvent>();
}
