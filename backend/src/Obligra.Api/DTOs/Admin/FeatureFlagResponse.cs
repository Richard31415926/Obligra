namespace Obligra.Api.DTOs.Admin;

// Report the current flag state without exposing EF tracking or storage fields.
public sealed class FeatureFlagResponse
{
    public required Guid Id { get; init; }
    public required string Key { get; init; }
    public required string Description { get; init; }
    public required bool IsEnabled { get; init; }
    public required string Audience { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
