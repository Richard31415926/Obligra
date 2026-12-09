using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;

namespace Obligra.Api.DTOs.Contracts;

// Allow the API to combine search, filters, sorting and pagination.
public sealed class ContractListQuery : PagedRequest
{
    public ContractStatus? Status { get; set; }
    public RiskTier? RiskTier { get; set; }
    public Guid? OwnerUserId { get; set; }
    public Guid? CounterpartyId { get; set; }
    public DateOnly? ExpiringBefore { get; set; }
    public DateOnly? ExpiringAfter { get; set; }
}
