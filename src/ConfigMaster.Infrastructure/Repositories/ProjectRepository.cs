using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConfigMaster.Infrastructure.Repositories;

public sealed class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(project => project.Id == id, cancellationToken);

    public Task<Project?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Projects
            .AsNoTracking()
            .AsSplitQuery()
            .Include(project => project.FeatureFlags.OrderBy(flag => flag.Key))
            .Include(project => project.ConfigEntries.OrderBy(entry => entry.Key))
            .FirstOrDefaultAsync(project => project.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Projects
            .AsNoTracking()
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<Project>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = db.Projects.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(project =>
                EF.Functions.Like(project.Name, $"%{term}%") ||
                EF.Functions.Like(project.Description, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Project>(items, page, pageSize, totalCount);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Projects.AnyAsync(project => project.Id == id, cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        db.Projects.CountAsync(cancellationToken);

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Project project, CancellationToken cancellationToken = default)
    {
        var existing = await db.Projects
            .FirstOrDefaultAsync(item => item.Id == project.Id, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        existing.Name = project.Name;
        existing.Description = project.Description;

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await db.Projects
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (project is null)
        {
            return false;
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
