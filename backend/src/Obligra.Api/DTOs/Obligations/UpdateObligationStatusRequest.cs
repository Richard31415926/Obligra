using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Obligations;

public sealed class UpdateObligationStatusRequest
{
    public ObligationStatus Status { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? CycleId { get; set; }
}
