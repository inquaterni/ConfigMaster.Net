using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Web.ViewModels;

public sealed class FeatureFlagIndexViewModel
{
    public PagedResult<FeatureFlag> Page { get; init; } = PagedResult<FeatureFlag>.Empty(1, 0);

    public string? Search { get; init; }

    public Guid? ProjectId { get; init; }

    public IReadOnlyList<Project> AvailableProjects { get; init; } = Array.Empty<Project>();
}
