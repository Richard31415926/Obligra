using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Obligations;

// Request a status change for the obligation or a referenced cycle.
public sealed class UpdateObligationStatusRequest
{
    public ObligationStatus Status { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? CycleId { get; set; }
}
