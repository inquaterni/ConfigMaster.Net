using ConfigMaster.Core.Common;
using ConfigMaster.Core.Contracts;
using ConfigMaster.Core.Entities;

namespace ConfigMaster.Core.Services;

public interface IProjectService
{
    Task<PagedResult<Project>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Project?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<Project>> CreateAsync(
        ProjectInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<Project>> UpdateAsync(
        Guid id,
        ProjectInput input,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
