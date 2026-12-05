using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Contracts;

public sealed record ProjectInput(string Name, string Description);

public sealed record FeatureFlagCreateInput(
    Guid ProjectId,
    string Key,
    bool Enabled,
    string Description);

public sealed record FeatureFlagUpdateInput(
    string Key,
    bool Enabled,
    string Description);

public sealed record ConfigEntryCreateInput(
    Guid ProjectId,
    string Key,
    string Value);

public sealed record ConfigEntryUpdateInput(
    string Key,
    string Value);

public sealed record DashboardSummary(
    int ProjectCount,
    int FeatureFlagCount,
    int EnabledFeatureFlagCount,
    int ConfigEntryCount,
    IReadOnlyList<Project> RecentProjects);
