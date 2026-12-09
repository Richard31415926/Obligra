using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Contracts;

// Supply the contract workspace with related operational records in one response.
public sealed class ContractDetailResponse
{
    public required Guid Id { get; init; }
    public required string ContractNumber { get; init; }
    public required string Title { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus Status { get; init; }
    public required RiskTier RiskTier { get; init; }
    public required string CounterpartyName { get; init; }
    public Guid OwnerUserId { get; init; }
    public required string GoverningRegion { get; init; }
    public required DateOnly EffectiveDate { get; init; }
    public required DateOnly ExpirationDate { get; init; }
    public required bool AutoRenew { get; init; }
    public required int NoticePeriodDays { get; init; }
    public required string RenewalTerms { get; init; }
    public required string OwnerName { get; init; }
    public required string Summary { get; init; }
    public required string? RenewalRiskNotes { get; init; }
    public required IReadOnlyCollection<ContractTagDto> Tags { get; init; }
    public required IReadOnlyCollection<ContractVersionDto> Versions { get; init; }
    public required IReadOnlyCollection<ContractDocumentDto> Documents { get; init; }
    public required IReadOnlyCollection<ContractTimelineItemDto> Timeline { get; init; }
    public required IReadOnlyCollection<ContractLinkedObligationDto> Obligations { get; init; }
    public required IReadOnlyCollection<ContractServiceCreditDto> ServiceCreditEvents { get; init; }
}

public sealed class ContractTagDto
{
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string ColorHex { get; init; }
}

public sealed class ContractVersionDto
{
    public required int VersionNumber { get; init; }
    public required bool IsCurrent { get; init; }
    public required string ChangeSummary { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}

public sealed class ContractDocumentDto
{
    public required Guid Id { get; init; }
    public required string FileName { get; init; }
    public required string DocumentType { get; init; }
    public required string MimeType { get; init; }
    public required DateTimeOffset UploadedAt { get; init; }
}

public sealed class ContractTimelineItemDto
{
    public required DateTimeOffset Timestamp { get; init; }
    public required string Type { get; init; }
    public required string ActorName { get; init; }
    public required string Description { get; init; }
}

public sealed class ContractLinkedObligationDto
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required ObligationStatus Status { get; init; }
    public required DateOnly? DueDate { get; init; }
    public required string OwnerName { get; init; }
}

public sealed class ContractServiceCreditDto
{
    public required Guid Id { get; init; }
    public required DateOnly EventDate { get; init; }
    public required decimal Amount { get; init; }
    public required bool IsBreachExposure { get; init; }
    public required ServiceCreditSeverity Severity { get; init; }
    public required string Description { get; init; }
}
