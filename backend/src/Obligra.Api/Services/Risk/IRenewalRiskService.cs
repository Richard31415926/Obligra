namespace Obligra.Api.Services.Risk;

public interface IRenewalRiskService
{
    Task<int> RefreshRenewalRiskFlagsAsync(CancellationToken cancellationToken);
}
