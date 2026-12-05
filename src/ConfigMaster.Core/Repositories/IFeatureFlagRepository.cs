using ConfigMaster.Core.Common;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Repositories;

public interface IFeatureFlagRepository
{
    Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FeatureFlag>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<FeatureFlag?> GetByProjectAndKeyAsync(
        Guid projectId,
        string key,
        CancellationToken cancellationToken = default);

    Task<PagedResult<FeatureFlag>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    Task<int> CountEnabledAsync(CancellationToken cancellationToken = default);

    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task AddAsync(FeatureFlag flag, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(FeatureFlag flag, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
