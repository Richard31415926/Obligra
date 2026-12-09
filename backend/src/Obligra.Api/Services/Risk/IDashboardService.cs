using Obligra.Api.DTOs.Common;

namespace Obligra.Api.Services.Risk;

// Separate dashboard aggregation from HTTP routing.
public interface IDashboardService
{
    Task<ManagementDashboardResponse> GetManagementDashboardAsync(CancellationToken cancellationToken);
}
