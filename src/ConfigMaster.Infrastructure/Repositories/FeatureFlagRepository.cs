using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;
using ConfigMaster.Core.Repositories;
using ConfigMaster.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ConfigMaster.Infrastructure.Repositories;

public sealed class FeatureFlagRepository(AppDbContext db) : IFeatureFlagRepository
{
    public Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.FeatureFlags
            .AsNoTracking()
            .Include(flag => flag.Project)
            .FirstOrDefaultAsync(flag => flag.Id == id, cancellationToken);

    public async Task<IReadOnlyList<FeatureFlag>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        await db.FeatureFlags
            .AsNoTracking()
            .Include(flag => flag.Project)
            .Where(flag => flag.ProjectId == projectId)
            .OrderBy(flag => flag.Key)
            .ToListAsync(cancellationToken);

    public Task<FeatureFlag?> GetByProjectAndKeyAsync(
        Guid projectId,
        string key,
        CancellationToken cancellationToken = default) =>
        db.FeatureFlags
            .AsNoTracking()
            .FirstOrDefaultAsync(
                flag => flag.ProjectId == projectId && flag.Key == key,
                cancellationToken);

    public async Task<PagedResult<FeatureFlag>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = db.FeatureFlags.AsNoTracking();

        if (projectId.HasValue)
        {
            query = query.Where(flag => flag.ProjectId == projectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(flag =>
                EF.Functions.Like(flag.Key, $"%{term}%") ||
                EF.Functions.Like(flag.Description, $"%{term}%") ||
                EF.Functions.Like(flag.Project!.Name, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(flag => flag.Project)
            .OrderBy(flag => flag.Key)
            .ThenBy(flag => flag.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FeatureFlag>(items, page, pageSize, totalCount);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default) =>
        db.FeatureFlags.CountAsync(cancellationToken);

    public Task<int> CountEnabledAsync(CancellationToken cancellationToken = default) =>
        db.FeatureFlags.CountAsync(flag => flag.Enabled, cancellationToken);

    public Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        db.FeatureFlags.CountAsync(flag => flag.ProjectId == projectId, cancellationToken);

    public async Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        db.FeatureFlags.Add(flag);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(FeatureFlag flag, CancellationToken cancellationToken = default)
    {
        var existing = await db.FeatureFlags
            .FirstOrDefaultAsync(item => item.Id == flag.Id, cancellationToken);

        if (existing is null)
        {
            return false;
        }

        existing.Key = flag.Key;
        existing.Enabled = flag.Enabled;
        existing.Description = flag.Description;

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var flag = await db.FeatureFlags
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (flag is null)
        {
            return false;
        }

        db.FeatureFlags.Remove(flag);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
