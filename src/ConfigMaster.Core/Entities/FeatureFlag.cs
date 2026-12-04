namespace ConfigMaster.Core.Entities;

/// <summary>
/// A named boolean switch that belongs to a project.
/// </summary>
public class FeatureFlag
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public string Key { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
