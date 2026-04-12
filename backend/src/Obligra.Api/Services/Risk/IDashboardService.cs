using Obligra.Api.DTOs.Common;

namespace Obligra.Api.Services.Risk;

public interface IDashboardService
{
    Task<ManagementDashboardResponse> GetManagementDashboardAsync(CancellationToken cancellationToken);
}
