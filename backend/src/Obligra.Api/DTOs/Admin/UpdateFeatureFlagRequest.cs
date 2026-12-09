namespace Obligra.Api.DTOs.Admin;

// Carry the requested state for a named flag; the route supplies its key.
public sealed class UpdateFeatureFlagRequest
{
    public bool IsEnabled { get; set; }
}
