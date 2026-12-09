using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Contracts;

// Keep portfolio rows compact while including obligation counts that help prioritize work.
public sealed class ContractListItemResponse
{
    public required Guid Id { get; init; }
    public required string ContractNumber { get; init; }
    public required string Title { get; init; }
    public required string CounterpartyName { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus Status { get; init; }
    public required RiskTier RiskTier { get; init; }
    public required DateOnly EffectiveDate { get; init; }
    public required DateOnly ExpirationDate { get; init; }
    public required string OwnerName { get; init; }
    public required int OpenObligations { get; init; }
    public required int OverdueObligations { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
