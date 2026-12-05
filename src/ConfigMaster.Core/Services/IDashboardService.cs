using ConfigMaster.Core.Contracts;

namespace ConfigMaster.Core.Services;

public interface IDashboardService
{
    Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
}
