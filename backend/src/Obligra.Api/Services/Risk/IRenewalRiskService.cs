namespace Obligra.Api.Services.Risk;

// Expose notice-window recalculation without requiring the caller to understand its rules.
public interface IRenewalRiskService
{
    Task<int> RefreshRenewalRiskFlagsAsync(CancellationToken cancellationToken);
}
