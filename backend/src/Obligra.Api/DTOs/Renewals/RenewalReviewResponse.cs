namespace Obligra.Api.DTOs.Renewals;

// Expose a historical renewal review for the detail timeline.
public sealed class RenewalReviewResponse
{
    public required Guid Id { get; init; }
    public required string ReviewerName { get; init; }
    public required string Outcome { get; init; }
    public required string Notes { get; init; }
    public required DateTimeOffset ReviewedAt { get; init; }
}
