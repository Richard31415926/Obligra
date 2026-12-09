namespace Obligra.Api.Options;

// Bind the configured web origins allowed to call the API cross-origin.
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } =
    [
        "http://localhost:4200",
        "http://127.0.0.1:4200"
    ];
}
