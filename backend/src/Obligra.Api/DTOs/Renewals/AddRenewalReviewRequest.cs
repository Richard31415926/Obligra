namespace Obligra.Api.DTOs.Renewals;

public sealed class AddRenewalReviewRequest
{
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}
