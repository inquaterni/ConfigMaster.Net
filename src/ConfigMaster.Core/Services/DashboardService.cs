using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Repositories;

namespace ConfigMaster.Core.Services;

public sealed class DashboardService(
    IProjectRepository projects,
    IFeatureFlagRepository flags,
    IConfigEntryRepository entries)
    : IDashboardService
{
    private const int RecentProjectCount = 4;

    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var projectCount = await projects.CountAsync(cancellationToken);
        var flagCount = await flags.CountAsync(cancellationToken);
        var enabledFlagCount = await flags.CountEnabledAsync(cancellationToken);
        var configCount = await entries.CountAsync(cancellationToken);
        var projects1 = await projects.GetAllAsync(cancellationToken);

        var recentProjects = projects1
            .OrderByDescending(project => project.CreatedAt)
            .ThenBy(project => project.Name, StringComparer.Ordinal)
            .Take(RecentProjectCount)
            .ToList();

        return new DashboardSummary(
            projectCount,
            flagCount,
            enabledFlagCount,
            configCount,
            recentProjects);
    }
}
