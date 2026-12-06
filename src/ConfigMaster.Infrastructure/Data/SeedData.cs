using ConfigMaster.Core.Entities;

namespace ConfigMaster.Infrastructure.Data;

/// <summary>
/// Deterministic demo data. Fixed keys and timestamps keep tests and
/// screenshots reproducible.
/// </summary>
public static class SeedData
{
    public static readonly DateTime SeedTimestamp =
        new(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    public static readonly Guid WebAppId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid MobileAppId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly Guid DarkModeFlagId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid BetaSearchFlagId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid PushNotificationsFlagId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    public static readonly Guid MaxUploadSizeConfigId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    public static readonly Guid ApiRateLimitConfigId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    public static readonly Project[] Projects =
    {
        new()
        {
            Id = WebAppId,
            Name = "Web App",
            Description = "Main web application",
            CreatedAt = SeedTimestamp
        },
        new()
        {
            Id = MobileAppId,
            Name = "Mobile App",
            Description = "iOS and Android app",
            CreatedAt = SeedTimestamp
        }
    };

    public static readonly FeatureFlag[] FeatureFlags =
    {
        new()
        {
            Id = DarkModeFlagId,
            ProjectId = WebAppId,
            Key = "dark_mode",
            Enabled = true,
            Description = "Enable dark mode UI",
            CreatedAt = SeedTimestamp
        },
        new()
        {
            Id = BetaSearchFlagId,
            ProjectId = WebAppId,
            Key = "beta_search",
            Enabled = false,
            Description = "New search algorithm",
            CreatedAt = SeedTimestamp
        },
        new()
        {
            Id = PushNotificationsFlagId,
            ProjectId = MobileAppId,
            Key = "push_notifications",
            Enabled = true,
            Description = "Enable push notifications",
            CreatedAt = SeedTimestamp
        }
    };

    public static readonly ConfigEntry[] ConfigEntries =
    {
        new()
        {
            Id = MaxUploadSizeConfigId,
            ProjectId = WebAppId,
            Key = "max_upload_size_mb",
            Value = "50",
            CreatedAt = SeedTimestamp
        },
        new()
        {
            Id = ApiRateLimitConfigId,
            ProjectId = MobileAppId,
            Key = "api_rate_limit",
            Value = "1000",
            CreatedAt = SeedTimestamp
        }
    };
}
