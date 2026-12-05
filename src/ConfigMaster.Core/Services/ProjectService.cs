using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Options;
using ConfigMaster.Core.Repositories;
using Microsoft.Extensions.Options;

namespace ConfigMaster.Core.Services;

public sealed class ProjectService : IProjectService
{
    private readonly IProjectRepository _projects;
    private readonly IOptions<AppSettings> _settings;
    private readonly TimeProvider _timeProvider;

    public ProjectService(
        IProjectRepository projects,
        IOptions<AppSettings> settings,
        TimeProvider timeProvider)
    {
        _projects = projects;
        _settings = settings;
        _timeProvider = timeProvider;
    }

    public async Task<PagedResult<Project>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var (effectivePage, effectivePageSize) = Paging.Normalize(page, pageSize, _settings.Value);
        return await _projects.GetPagedAsync(
            effectivePage,
            effectivePageSize,
            Normalize(search),
            cancellationToken);
    }

    public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _projects.GetAllAsync(cancellationToken);

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _projects.GetByIdAsync(id, cancellationToken);

    public Task<Project?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _projects.GetWithDetailsAsync(id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        _projects.CountAsync(cancellationToken);

    public async Task<ServiceResult<Project>> CreateAsync(
        ProjectInput input,
        CancellationToken cancellationToken = default)
    {
        var name = Normalize(input.Name);
        var description = Normalize(input.Description);

        var validationError = Validate(name, description);
        if (validationError is not null)
        {
            return ServiceResult<Project>.Failure(ServiceError.Validation, validationError);
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        };

        await _projects.AddAsync(project, cancellationToken);
        return ServiceResult<Project>.Success(project);
    }

    public async Task<ServiceResult<Project>> UpdateAsync(
        Guid id,
        ProjectInput input,
        CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return ServiceResult<Project>.Failure(ServiceError.NotFound, "Project not found.");
        }

        var name = Normalize(input.Name);
        var description = Normalize(input.Description);

        var validationError = Validate(name, description);
        if (validationError is not null)
        {
            return ServiceResult<Project>.Failure(ServiceError.Validation, validationError);
        }

        project.Name = name;
        project.Description = description;

        if (!await _projects.UpdateAsync(project, cancellationToken))
        {
            return ServiceResult<Project>.Failure(ServiceError.NotFound, "Project not found.");
        }

        return ServiceResult<Project>.Success(project);
    }

    public async Task<ServiceResult> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!_settings.Value.Api.AllowProjectDeletion)
        {
            return ServiceResult.Failure(
                ServiceError.Forbidden,
                "Project deletion is disabled in settings.");
        }

        if (!await _projects.DeleteAsync(id, cancellationToken))
        {
            return ServiceResult.Failure(ServiceError.NotFound, "Project not found.");
        }

        return ServiceResult.Success();
    }

    private string? Validate(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Enter a project name.";
        }

        if (name.Length > 100)
        {
            return "Project name cannot exceed 100 characters.";
        }

        if (description.Length > 1000)
        {
            return "Project description cannot exceed 1000 characters.";
        }

        if (_settings.Value.Api.RequireProjectDescription && string.IsNullOrWhiteSpace(description))
        {
            return "Project description is required by the current settings.";
        }

        return null;
    }

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
}
