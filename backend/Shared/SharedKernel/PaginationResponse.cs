using System.Text.Json.Serialization;

namespace SharedKernel;

public record PaginationResponse<T>
{
    [JsonConstructor]
    public PaginationResponse(
        IReadOnlyList<T> items,
        int totalCount,
        int page,
        int pageSize,
        int totalPages)
    {
        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
        TotalPages = totalPages;
    }

    public PaginationResponse(
        IReadOnlyList<T> items,
        int totalCount,
        int page,
        int pageSize)
        : this(items, totalCount, page, pageSize, CalculateTotalPages(totalCount, pageSize))
    {
    }

    public IReadOnlyList<T> Items { get; init; }

    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalPages { get; init; }

    private static int CalculateTotalPages(int totalCount, int pageSize) =>
        totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
}
