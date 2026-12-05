using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Services;

public interface IFeatureFlagService
{
    Task<PagedResult<FeatureFlag>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FeatureFlag>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<FeatureFlag?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    Task<int> CountEnabledAsync(CancellationToken cancellationToken = default);

    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ServiceResult<FeatureFlag>> CreateAsync(
        FeatureFlagCreateInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<FeatureFlag>> UpdateAsync(
        Guid id,
        FeatureFlagUpdateInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<FeatureFlag>> SetEnabledAsync(
        Guid id,
        bool enabled,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
