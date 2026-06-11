namespace FintechLedger.Api.Common.Pagination;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public static PagedResponse<T> Create(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        int totalPages = totalCount == 0
            ? 0
            : ((totalCount - 1) / pageSize) + 1;

        return new PagedResponse<T>(items, page, pageSize, totalCount, totalPages);
    }
}
