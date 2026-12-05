using System.ComponentModel.DataAnnotations;

namespace ConfigMaster.Core.Options;

/// <summary>
/// Strongly typed application settings bound from appsettings.json.
/// </summary>
public sealed class AppSettings : IValidatableObject
{
    public const string SectionName = "AppSettings";

    public ServiceOptions Service { get; set; } = new();

    public ApiOptions Api { get; set; } = new();

    public FeatureFlagOptions FeatureFlags { get; set; } = new();

    public ConfigEntryOptions ConfigEntries { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var nested = new (object? Value, string Name)[]
        {
            (Service, nameof(Service)),
            (Api, nameof(Api)),
            (FeatureFlags, nameof(FeatureFlags)),
            (ConfigEntries, nameof(ConfigEntries))
        };

        foreach (var (value, name) in nested)
        {
            if (value is null)
            {
                yield return new ValidationResult($"{name} section is required.", [name]);
                continue;
            }

            var results = new List<ValidationResult>();
            var context = new ValidationContext(value);
            if (Validator.TryValidateObject(value, context, results, validateAllProperties: true)) continue;
            foreach (var result in results)
            {
                var members = result.MemberNames.Select(member => $"{name}.{member}");
                yield return new ValidationResult($"{name}: {result.ErrorMessage}", members);
            }
        }
    }
}

public sealed class ServiceOptions
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = "ConfigMaster";

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Version { get; set; } = "1.0.0";

    [Required]
    [StringLength(50, MinimumLength = 1)]
    public string Environment { get; set; } = "Development";
}

public sealed class ApiOptions : IValidatableObject
{
    [Range(1, 1000)]
    public int DefaultPageSize { get; set; } = 10;

    [Range(1, 1000)]
    public int MaxPageSize { get; set; } = 50;

    public bool AllowProjectDeletion { get; set; } = true;

    public bool AllowFlagDeletion { get; set; } = true;

    public bool AllowConfigDeletion { get; set; } = true;

    public bool RequireProjectDescription { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaxPageSize < DefaultPageSize)
        {
            yield return new ValidationResult(
                "MaxPageSize must be greater than or equal to DefaultPageSize.",
                [nameof(MaxPageSize)]);
        }
    }
}

public sealed class FeatureFlagOptions
{
    public bool DefaultEnabled { get; set; } = true;

    [Range(1, 10000)]
    public int MaxPerProject { get; set; } = 100;
}

public sealed class ConfigEntryOptions
{
    [Range(1, 4096)]
    public int MaxValueLength { get; set; } = 4096;
}
