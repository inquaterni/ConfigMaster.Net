namespace ConfigMaster.UITests.Infrastructure;

/// <summary>
/// Immutable snapshots captured while the details page is still open.
/// Page objects read from the live DOM, so tests must not keep them after navigation.
/// </summary>
public sealed record TestProject(Guid Id, string Name);

public sealed record TestFeatureFlag(Guid Id, string Key);

public sealed record TestConfigEntry(Guid Id, string Key, string Value);
