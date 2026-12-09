using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Obligra.Api.Data;
using Obligra.Api.Options;

namespace Obligra.Api.Services.Risk;

public sealed class RenewalRiskService(
    ObligraDbContext dbContext,
    IOptions<RiskOptions> options) : IRenewalRiskService
{
    public async Task<int> RefreshRenewalRiskFlagsAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // Compare the notice deadline, not the expiration date, with the configured horizon.
        var threshold = today.AddDays(options.Value.NoticeWindowDays);

        var contracts = await dbContext.Contracts
            .Include(x => x.RenewalRecords)
            .ToListAsync(cancellationToken);

        var count = 0;
        foreach (var contract in contracts)
        {
            var atRisk = contract.RenewalRecords.Any(r => r.NoticeDeadline <= threshold);
            var notes = atRisk ? "Within notice window; active review required." : null;

            if (contract.RenewalRiskNotes != notes)
            {
                contract.RenewalRiskNotes = notes;
                count++;
            }
        }

        if (count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return count;
    }
}
