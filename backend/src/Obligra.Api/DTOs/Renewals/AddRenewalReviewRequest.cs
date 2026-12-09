namespace Obligra.Api.DTOs.Renewals;

// Record an owner review and its rationale separately from the renewal record.
public sealed class AddRenewalReviewRequest
{
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}
