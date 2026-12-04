namespace ConfigMaster.Core.Entities;

/// <summary>
/// A project groups feature flags and configuration entries.
/// </summary>
public class Project
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<FeatureFlag> FeatureFlags { get; set; } = new List<FeatureFlag>();

    public ICollection<ConfigEntry> ConfigEntries { get; set; } = new List<ConfigEntry>();
}
