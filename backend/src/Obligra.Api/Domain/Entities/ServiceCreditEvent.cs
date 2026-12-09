using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Record the financial impact of a service incident against its contract and obligation.
public sealed class ServiceCreditEvent : EntityBase
{
    public Guid ContractId { get; set; }
    public Guid? ObligationId { get; set; }
    public DateOnly EventDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public ServiceCreditSeverity Severity { get; set; } = ServiceCreditSeverity.Moderate;
    public ServiceCreditStatus Status { get; set; } = ServiceCreditStatus.Open;
    public bool IsBreachExposure { get; set; }
    public Guid ReportedByUserId { get; set; }

    public Contract Contract { get; set; } = null!;
    public Obligation? Obligation { get; set; }
}
