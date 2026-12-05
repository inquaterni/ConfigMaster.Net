using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConfigMaster.Infrastructure.Repositories;

public sealed class ConfigEntryRepository(AppDbContext db) : IConfigEntryRepository
{
    public Task<ConfigEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.ConfigEntries
            .AsNoTracking()
            .Include(entry => entry.Project)
            .FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ConfigEntry>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        await db.ConfigEntries
            .AsNoTracking()
            .Include(entry => entry.Project)
            .Where(entry => entry.ProjectId == projectId)
            .OrderBy(entry => entry.Key)
            .ToListAsync(cancellationToken);

    public Task<ConfigEntry?> GetByProjectAndKeyAsync(
        Guid projectId,
        string key,
        CancellationToken cancellationToken = default) =>
        db.ConfigEntries
            .AsNoTracking()
            .FirstOrDefaultAsync(
                entry => entry.ProjectId == projectId && entry.Key == key,
                cancellationToken);

    public async Task<PagedResult<ConfigEntry>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = db.ConfigEntries.AsNoTracking();

        if (projectId.HasValue)
        {
            query = query.Where(entry => entry.ProjectId == projectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(entry =>
                EF.Functions.Like(entry.Key, $"%{term}%") ||
                EF.Functions.Like(entry.Value, $"%{term}%") ||
                EF.Functions.Like(entry.Project!.Name, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(entry => entry.Project)
            .OrderBy(entry => entry.Key)
            .ThenBy(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ConfigEntry>(items, page, pageSize, totalCount);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        db.ConfigEntries.CountAsync(cancellationToken);

    public Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        db.ConfigEntries.CountAsync(entry => entry.ProjectId == projectId, cancellationToken);

    public async Task AddAsync(ConfigEntry entry, CancellationToken cancellationToken = default)
    {
        db.ConfigEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(ConfigEntry entry, CancellationToken cancellationToken = default)
    {
        var existing = await db.ConfigEntries
            .FirstOrDefaultAsync(item => item.Id == entry.Id, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        existing.Key = entry.Key;
        existing.Value = entry.Value;

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await db.ConfigEntries
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (entry is null)
        {
            return false;
        }

        db.ConfigEntries.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
