using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;

namespace Obligra.Api.DTOs.Obligations;

// Describe server-side filtering and ordering for the obligation workspace.
public sealed class ObligationListQuery : PagedRequest
{
    public Guid? ContractId { get; set; }
    public Guid? OwnerUserId { get; set; }
    public Guid? CounterpartyId { get; set; }
    public ObligationStatus? Status { get; set; }
    public ObligationCategory? Category { get; set; }
    public RiskTier? ContractRiskTier { get; set; }
    public bool? RequiresEvidence { get; set; }
    public DateOnly? DueBefore { get; set; }
    public DateOnly? DueAfter { get; set; }
}
