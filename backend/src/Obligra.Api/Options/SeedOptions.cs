namespace Obligra.Api.Options;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool RunOnStartup { get; set; } = true;
}
