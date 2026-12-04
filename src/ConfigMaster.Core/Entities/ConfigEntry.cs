namespace ConfigMaster.Core.Entities;

/// <summary>
/// A key/value configuration entry that belongs to a project.
/// </summary>
public class ConfigEntry
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
