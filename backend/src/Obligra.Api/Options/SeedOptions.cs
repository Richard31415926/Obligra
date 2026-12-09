namespace Obligra.Api.Options;

// Control demo seeding separately from database schema setup.
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool RunOnStartup { get; set; } = true;
}
