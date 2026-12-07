using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Web.ViewModels;

public sealed class ProjectIndexViewModel
{
    public PagedResult<Project> Page { get; init; } = PagedResult<Project>.Empty(1, 0);

    public string? Search { get; init; }
}
