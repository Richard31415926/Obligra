namespace Obligra.Api.Options;

// Define the timing horizons used to surface upcoming work and renewal pressure.
public sealed class RiskOptions
{
    public const string SectionName = "Risk";

    public int DueSoonDays { get; set; } = 14;
    public int NoticeWindowDays { get; set; } = 60;
    public decimal OverdueWeight { get; set; } = 1m;
    public decimal AtRiskWeight { get; set; } = 0.6m;
    public decimal RenewalWeight { get; set; } = 0.8m;
}
