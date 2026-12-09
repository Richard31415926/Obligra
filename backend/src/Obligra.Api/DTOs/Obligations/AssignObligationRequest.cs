namespace Obligra.Api.DTOs.Obligations;

// Identify the person responsible for upcoming work or review.
public sealed class AssignObligationRequest
{
    public Guid AssignedUserId { get; set; }
    public bool IsPrimary { get; set; } = true;
    public string AssignmentRole { get; set; } = "Owner";
}
