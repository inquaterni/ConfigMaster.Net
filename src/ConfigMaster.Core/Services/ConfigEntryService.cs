using System.Text.RegularExpressions;
using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Core.Services;

public sealed partial class ConfigEntryService(
    IConfigEntryRepository entries,
    IProjectRepository projects,
    IOptions<AppSettings> settings,
    TimeProvider timeProvider)
    : IConfigEntryService
{
    private static readonly Regex KeyPattern = KeyRegex();

    public async Task<PagedResult<ConfigEntry>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var (effectivePage, effectivePageSize) = Paging.Normalize(page, pageSize, settings.Value);
        return await entries.GetPagedAsync(
            effectivePage,
            effectivePageSize,
            projectId,
            Normalize(search),
            cancellationToken);
    }

    public Task<IReadOnlyList<ConfigEntry>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        entries.GetByProjectIdAsync(projectId, cancellationToken);

    public Task<ConfigEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        entries.GetByIdAsync(id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        entries.CountAsync(cancellationToken);

    public Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        entries.CountByProjectAsync(projectId, cancellationToken);

    public async Task<ServiceResult<ConfigEntry>> CreateAsync(
        ConfigEntryCreateInput input,
        CancellationToken cancellationToken = default)
    {
        var key = Normalize(input.Key);
        var value = Normalize(input.Value);

        var validationError = Validate(key, value);
        if (validationError is not null)
        {
            return ServiceResult<ConfigEntry>.Failure(ServiceError.Validation, validationError);
        }

        if (!await projects.ExistsAsync(input.ProjectId, cancellationToken))
        {
            return ServiceResult<ConfigEntry>.Failure(
                ServiceError.Validation,
                "The selected project does not exist.");
        }

        if (await entries.GetByProjectAndKeyAsync(input.ProjectId, key, cancellationToken) is not null)
        {
            return ServiceResult<ConfigEntry>.Failure(
                ServiceError.Conflict,
                "A configuration entry with this key already exists in this project.");
        }

        var entry = new ConfigEntry
        {
            Id = Guid.NewGuid(),
            ProjectId = input.ProjectId,
            Key = key,
            Value = value,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        await entries.AddAsync(entry, cancellationToken);
        return ServiceResult<ConfigEntry>.Success(entry);
    }

    public async Task<ServiceResult<ConfigEntry>> UpdateAsync(
        Guid id,
        ConfigEntryUpdateInput input,
        CancellationToken cancellationToken = default)
    {
        var entry = await entries.GetByIdAsync(id, cancellationToken);
        if (entry is null)
        {
            return ServiceResult<ConfigEntry>.Failure(ServiceError.NotFound, "Configuration entry not found.");
        }

        var key = Normalize(input.Key);
        var value = Normalize(input.Value);

        var validationError = Validate(key, value);
        if (validationError is not null)
        {
            return ServiceResult<ConfigEntry>.Failure(ServiceError.Validation, validationError);
        }

        var duplicate = await entries.GetByProjectAndKeyAsync(entry.ProjectId, key, cancellationToken);
        if (duplicate is not null && duplicate.Id != id)
        {
            return ServiceResult<ConfigEntry>.Failure(
                ServiceError.Conflict,
                "A configuration entry with this key already exists in this project.");
        }

        entry.Key = key;
        entry.Value = value;

        if (!await entries.UpdateAsync(entry, cancellationToken))
        {
            return ServiceResult<ConfigEntry>.Failure(ServiceError.NotFound, "Configuration entry not found.");
        }

        return ServiceResult<ConfigEntry>.Success(entry);
    }

    public async Task<ServiceResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!settings.Value.Api.AllowConfigDeletion)
        {
            return ServiceResult.Failure(
                ServiceError.Forbidden,
                "Configuration entry deletion is disabled in settings.");
        }

        if (!await entries.DeleteAsync(id, cancellationToken))
        {
            return ServiceResult.Failure(ServiceError.NotFound, "Configuration entry not found.");
        }

        return ServiceResult.Success();
    }

    private string? Validate(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return "Enter a configuration key.";
        }

        if (key.Length is < 2 or > 64)
        {
            return "Key must be between 2 and 64 characters.";
        }

        if (!KeyPattern.IsMatch(key))
        {
            return "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.";
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return "Enter a configuration value.";
        }

        if (value.Length > settings.Value.ConfigEntries.MaxValueLength)
        {
            return $"Value cannot exceed {settings.Value.ConfigEntries.MaxValueLength} characters.";
        }

        return null;
    }

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
    [GeneratedRegex("^[a-z][a-z0-9_.-]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex KeyRegex();
}
