using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Tests.TestHelpers;

internal static class TestData
{
    public static readonly DateTime UtcNow = new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public static IOptions<AppSettings> CreateOptions(Action<AppSettings>? configure = null)
    {
        var settings = new AppSettings
        {
            Api = new ApiOptions { DefaultPageSize = 2, MaxPageSize = 50 },
            FeatureFlags = new FeatureFlagOptions { DefaultEnabled = true, MaxPerProject = 5 },
            ConfigEntries = new ConfigEntryOptions { MaxValueLength = 128 }
        };

        configure?.Invoke(settings);

        return Microsoft.Extensions.Options.Options.Create(settings);
    }

    public static TimeProvider CreateTimeProvider() =>
        new FixedTimeProvider(new DateTimeOffset(UtcNow));

    public static Project CreateProject(
        string name = "Web App",
        string description = "Main web application",
        Guid? id = null,
        DateTime? createdAt = null) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAt = createdAt ?? UtcNow
        };

    public static FeatureFlag CreateFlag(
        Guid projectId,
        string key = "dark_mode",
        bool enabled = true,
        Guid? id = null) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            ProjectId = projectId,
            Key = key,
            Enabled = enabled,
            Description = "Test flag",
            CreatedAt = UtcNow
        };

    public static ConfigEntry CreateConfigEntry(
        Guid projectId,
        string key = "max_upload_size_mb",
        string value = "50",
        Guid? id = null) =>
        new()
        {
            Id = id ?? Guid.NewGuid(),
            ProjectId = projectId,
            Key = key,
            Value = value,
            CreatedAt = UtcNow
        };

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
