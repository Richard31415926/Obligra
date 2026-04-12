using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

public sealed class ObligationDependency : EntityBase
{
    public Guid PredecessorObligationId { get; set; }
    public Guid DependentObligationId { get; set; }
    public DependencyType DependencyType { get; set; } = DependencyType.FinishToStart;
    public bool IsHardBlock { get; set; } = true;

    public Obligation PredecessorObligation { get; set; } = null!;
    public Obligation DependentObligation { get; set; } = null!;
}
