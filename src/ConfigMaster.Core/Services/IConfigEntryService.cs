using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Services;

public interface IConfigEntryService
{
    Task<PagedResult<ConfigEntry>> GetPagedAsync(
        int page,
        int pageSize,
        Guid? projectId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConfigEntry>> GetByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ConfigEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    Task<int> CountByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ServiceResult<ConfigEntry>> CreateAsync(
        ConfigEntryCreateInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ConfigEntry>> UpdateAsync(
        Guid id,
        ConfigEntryUpdateInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
