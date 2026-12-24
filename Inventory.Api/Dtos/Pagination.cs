namespace Inventory.Api.Dtos;

/// <summary>Bounded pagination parameters for list queries.</summary>
public sealed record PageRequest(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    string? SortBy = null,
    bool Descending = false)
{
    /// <summary>Clamps page and page size to safe bounded SQL query limits.</summary>
    public (int Skip, int Take, int SafePage, int SafePageSize) Normalize()
    {
        var safePage = Math.Max(1, Page);
        var safeSize = Math.Clamp(PageSize, 1, 200);
        return ((safePage - 1) * safeSize, safeSize, safePage, safeSize);
    }
}

/// <summary>Typed paginated list response envelope.</summary>
public sealed record PagedResult<TItem>(
    IReadOnlyList<TItem> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    /// <summary>Total number of pages for the current page size.</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}
