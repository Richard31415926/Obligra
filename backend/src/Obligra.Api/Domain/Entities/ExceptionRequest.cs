using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Keep a proposed extension or waiver separate from the decision and resulting deadline.
public sealed class ExceptionRequest : EntityBase
{
    public Guid ObligationId { get; set; }
    public Guid? ObligationCycleId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public ExceptionType Type { get; set; }
    public ExceptionStatus Status { get; set; } = ExceptionStatus.Pending;
    public DateOnly? RequestedDueDate { get; set; }
    public DateOnly OriginalDueDate { get; set; }
    public DateOnly? NewDueDate { get; set; }
    public string Justification { get; set; } = string.Empty;
    public Guid? ApproverUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? DecisionNotes { get; set; }

    public Obligation Obligation { get; set; } = null!;
    public ObligationCycle? ObligationCycle { get; set; }
    public User RequestedByUser { get; set; } = null!;
    public User? ApproverUser { get; set; }
}
