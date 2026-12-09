namespace Obligra.Api.Domain.Entities;

// Record the configured state of a named feature.
public sealed class FeatureFlag : EntityBase
{
    public string Key { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string Audience { get; set; } = "all";
    public Guid? UpdatedByUserId { get; set; }
}
