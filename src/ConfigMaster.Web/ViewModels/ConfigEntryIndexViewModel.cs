using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Web.ViewModels;

public sealed class ConfigEntryIndexViewModel
{
    public PagedResult<ConfigEntry> Page { get; init; } = PagedResult<ConfigEntry>.Empty(1, 0);

    public string? Search { get; init; }

    public Guid? ProjectId { get; init; }

    public IReadOnlyList<Project> AvailableProjects { get; init; } = Array.Empty<Project>();
}
