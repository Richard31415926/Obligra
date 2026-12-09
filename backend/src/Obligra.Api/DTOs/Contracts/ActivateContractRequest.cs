namespace Obligra.Api.DTOs.Contracts;

// Capture approval notes alongside the contract activation request.
public sealed class ActivateContractRequest
{
    public string ApprovalNotes { get; set; } = string.Empty;
}
