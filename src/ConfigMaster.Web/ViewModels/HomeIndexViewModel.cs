using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;

namespace ConfigMaster.Web.ViewModels;

public sealed class HomeIndexViewModel
{
    public DashboardSummary Summary { get; init; } = new(0, 0, 0, 0, Array.Empty<Project>());

    public ServiceOptions Service { get; init; } = new();
}
