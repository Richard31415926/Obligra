namespace Obligra.Api.DTOs.Obligations;

public sealed class AssignObligationRequest
{
    public Guid AssignedUserId { get; set; }
    public bool IsPrimary { get; set; } = true;
    public string AssignmentRole { get; set; } = "Owner";
}
