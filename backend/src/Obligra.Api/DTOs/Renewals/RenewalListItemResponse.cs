using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Renewals;

// Surface notice timing and negotiation status in the renewal list.
public sealed class RenewalListItemResponse
{
    public required Guid Id { get; init; }
    public required Guid ContractId { get; init; }
    public required string ContractTitle { get; init; }
    public required string CounterpartyName { get; init; }
    public required DateOnly NoticeDeadline { get; init; }
    public required DateOnly RenewalWindowStart { get; init; }
    public required DateOnly RenewalWindowEnd { get; init; }
    public required bool AutoRenew { get; init; }
    public required RenewalNegotiationStatus NegotiationStatus { get; init; }
    public required string RenewalOwnerName { get; init; }
    public required int DaysUntilNotice { get; init; }
    public required string RiskNotes { get; init; }
}
