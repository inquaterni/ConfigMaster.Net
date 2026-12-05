using ConfigMaster.Core.Options;

namespace ConfigMaster.Core.Services;

internal static class Paging
{
    public static (int Page, int PageSize) Normalize(
        int page,
        int pageSize,
        AppSettings settings)
    {
        var effectivePageSize = pageSize <= 0
            ? settings.Api.DefaultPageSize
            : pageSize;

        effectivePageSize = Math.Clamp(effectivePageSize, 1, settings.Api.MaxPageSize);
        var effectivePage = Math.Max(page, 1);

        return (effectivePage, effectivePageSize);
    }
}
