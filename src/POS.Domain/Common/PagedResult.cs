namespace POS.Domain.Common;

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    bool HasPrevious,
    bool HasNext)
{
    public static PagedResult<T> Empty(int page = 1, int pageSize = 10) =>
        new([], 0, page, pageSize, 0, false, false);

    public static PagedResult<T> Create(IEnumerable<T> items, int totalCount, int page, int pageSize)
    {
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<T>(items, totalCount, page, pageSize, totalPages, page > 1, page < totalPages);
    }
}
