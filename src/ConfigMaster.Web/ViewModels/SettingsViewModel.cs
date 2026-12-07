using ConfigMaster.Core.Options;

namespace ConfigMaster.Web.ViewModels;

public sealed class SettingsViewModel
{
    public AppSettings Settings { get; init; } = new();
}
