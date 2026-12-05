using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Repositories;

public interface IConfigEntryRepository
{
    Task<ConfigEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConfigEntry>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ConfigEntry?> GetByProjectAndKeyAsync(
        Guid projectId,
        string key,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ConfigEntry>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task AddAsync(ConfigEntry entry, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(ConfigEntry entry, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
