using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

/// <summary>Normalized pagination parameters for list endpoints.</summary>
public readonly record struct PageQuery
{
    /// <summary>Default 1-based page number.</summary>
    public const int DefaultPage = 1;

    /// <summary>Default maximum rows per page when callers omit <c>pageSize</c>.</summary>
    public const int DefaultPageSize = 200;

    /// <summary>Hard upper bound for rows per page.</summary>
    public const int MaxPageSize = 200;

    /// <summary>1-based page number.</summary>
    public int Page { get; }

    /// <summary>Number of rows requested per page (clamped to 1..200).</summary>
    public int PageSize { get; }

    /// <summary>SQL row offset calculated from <see cref="Page"/> and <see cref="PageSize"/>.</summary>
    public int Skip => (int)Math.Min(int.MaxValue, (long)(Page - 1) * PageSize);

    /// <summary>Creates a clamped pagination query.</summary>
    public PageQuery(int page = DefaultPage, int pageSize = DefaultPageSize)
    {
        Page = page < 1 ? DefaultPage : page;
        PageSize = pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);
    }

    /// <summary>Parses optional <c>page</c> and <c>pageSize</c> query parameters from the current HTTP request.</summary>
    public static PageQuery FromHttpContext(IHttpContextAccessor accessor)
    {
        var query = accessor.HttpContext?.Request.Query;
        if (query is null)
        {
            return new PageQuery(DefaultPage, DefaultPageSize);
        }

        var page = int.TryParse(query["page"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPage)
            ? parsedPage
            : DefaultPage;
        var pageSize = int.TryParse(query["pageSize"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedSize)
            ? parsedSize
            : DefaultPageSize;

        return new PageQuery(page, pageSize);
    }
}

/// <summary>Applies SQL pagination and writes standard pagination metadata headers.</summary>
internal static class PaginationExtensions
{
    internal const string TotalCountHeader = "X-Total-Count";
    internal const string PageHeader = "X-Page";
    internal const string PageSizeHeader = "X-Page-Size";
    internal const string TotalPagesHeader = "X-Total-Pages";

    internal static async Task<List<T>> ToPagedListAsync<T>(
        this IQueryable<T> query,
        IHttpContextAccessor accessor,
        CancellationToken cancellationToken = default)
    {
        var paging = PageQuery.FromHttpContext(accessor);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip(paging.Skip)
            .Take(paging.PageSize)
            .ToListAsync(cancellationToken);

        ApplyHeaders(accessor.HttpContext?.Response, paging, totalCount);
        return items;
    }

    internal static void ApplyHeaders(HttpResponse? response, PageQuery paging, int totalCount)
    {
        if (response is null)
        {
            return;
        }

        var culture = CultureInfo.InvariantCulture;
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)paging.PageSize);

        response.Headers[TotalCountHeader] = totalCount.ToString(culture);
        response.Headers[PageHeader] = paging.Page.ToString(culture);
        response.Headers[PageSizeHeader] = paging.PageSize.ToString(culture);
        response.Headers[TotalPagesHeader] = totalPages.ToString(culture);
    }
}
