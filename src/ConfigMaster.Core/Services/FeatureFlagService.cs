using System.Text.RegularExpressions;
using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Core.Services;

public sealed partial class FeatureFlagService(
    IFeatureFlagRepository flags,
    IProjectRepository projects,
    IOptions<AppSettings> settings,
    TimeProvider timeProvider)
    : IFeatureFlagService
{
    private static readonly Regex KeyPattern = KeyRegex();

    public async Task<PagedResult<FeatureFlag>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var (effectivePage, effectivePageSize) = Paging.Normalize(page, pageSize, settings.Value);
        return await flags.GetPagedAsync(
            effectivePage,
            effectivePageSize,
            projectId,
            Normalize(search),
            cancellationToken);
    }

    public Task<IReadOnlyList<FeatureFlag>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        flags.GetByProjectIdAsync(projectId, cancellationToken);

    public Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        flags.GetByIdAsync(id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        flags.CountAsync(cancellationToken);

    public Task<int> CountEnabledAsync(CancellationToken cancellationToken = default) =>
        flags.CountEnabledAsync(cancellationToken);

    public Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        flags.CountByProjectAsync(projectId, cancellationToken);

    public async Task<ServiceResult<FeatureFlag>> CreateAsync(
        FeatureFlagCreateInput input,
        CancellationToken cancellationToken = default)
    {
        var key = Normalize(input.Key);
        var description = Normalize(input.Description);

        var validationError = Validate(key, description);
        if (validationError is not null)
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.Validation, validationError);
        }

        if (!await projects.ExistsAsync(input.ProjectId, cancellationToken))
        {
            return ServiceResult<FeatureFlag>.Failure(
                ServiceError.Validation,
                "The selected project does not exist.");
        }

        var existingCount = await flags.CountByProjectAsync(input.ProjectId, cancellationToken);
        if (existingCount >= settings.Value.FeatureFlags.MaxPerProject)
        {
            return ServiceResult<FeatureFlag>.Failure(
                ServiceError.Validation,
                $"The maximum number of flags per project is {settings.Value.FeatureFlags.MaxPerProject}.");
        }

        if (await flags.GetByProjectAndKeyAsync(input.ProjectId, key, cancellationToken) is not null)
        {
            return ServiceResult<FeatureFlag>.Failure(
                ServiceError.Conflict,
                "A flag with this key already exists in this project.");
        }

        var flag = new FeatureFlag
        {
            Id = Guid.NewGuid(),
            ProjectId = input.ProjectId,
            Key = key,
            Enabled = input.Enabled,
            Description = description,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        await flags.AddAsync(flag, cancellationToken);
        return ServiceResult<FeatureFlag>.Success(flag);
    }

    public async Task<ServiceResult<FeatureFlag>> UpdateAsync(
        Guid id,
        FeatureFlagUpdateInput input,
        CancellationToken cancellationToken = default)
    {
        var flag = await flags.GetByIdAsync(id, cancellationToken);
        if (flag is null)
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.NotFound, "Feature flag not found.");
        }

        var key = Normalize(input.Key);
        var description = Normalize(input.Description);

        var validationError = Validate(key, description);
        if (validationError is not null)
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.Validation, validationError);
        }

        var duplicate = await flags.GetByProjectAndKeyAsync(flag.ProjectId, key, cancellationToken);
        if (duplicate is not null && duplicate.Id != id)
        {
            return ServiceResult<FeatureFlag>.Failure(
                ServiceError.Conflict,
                "A flag with this key already exists in this project.");
        }

        flag.Key = key;
        flag.Enabled = input.Enabled;
        flag.Description = description;

        if (!await flags.UpdateAsync(flag, cancellationToken))
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.NotFound, "Feature flag not found.");
        }

        return ServiceResult<FeatureFlag>.Success(flag);
    }

    public async Task<ServiceResult<FeatureFlag>> SetEnabledAsync(
        Guid id,
        bool enabled,
        CancellationToken cancellationToken = default)
    {
        var flag = await flags.GetByIdAsync(id, cancellationToken);
        if (flag is null)
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.NotFound, "Feature flag not found.");
        }

        flag.Enabled = enabled;

        if (!await flags.UpdateAsync(flag, cancellationToken))
        {
            return ServiceResult<FeatureFlag>.Failure(ServiceError.NotFound, "Feature flag not found.");
        }

        return ServiceResult<FeatureFlag>.Success(flag);
    }

    public async Task<ServiceResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!settings.Value.Api.AllowFlagDeletion)
        {
            return ServiceResult.Failure(
                ServiceError.Forbidden,
                "Feature flag deletion is disabled in settings.");
        }

        if (!await flags.DeleteAsync(id, cancellationToken))
        {
            return ServiceResult.Failure(ServiceError.NotFound, "Feature flag not found.");
        }

        return ServiceResult.Success();
    }

    private static string? Validate(string key, string description)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return "Enter a flag key.";
        }

        if (key.Length < 2 || key.Length > 64)
        {
            return "Key must be between 2 and 64 characters.";
        }

        if (!KeyPattern.IsMatch(key))
        {
            return "Key must start with a lowercase Latin letter and contain only lowercase letters, digits, dots, hyphens or underscores.";
        }

        if (description.Length > 500)
        {
            return "Flag description cannot exceed 500 characters.";
        }

        return null;
    }

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
    [GeneratedRegex("^[a-z][a-z0-9_.-]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex KeyRegex();
}
