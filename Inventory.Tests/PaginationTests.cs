using Inventory.Api.Helpers;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Inventory.Tests;

public sealed class PaginationTests
{
    [Fact]
    public void ClampsInvalidValuesAndComputesSkip()
    {
        var defaults = new PageQuery(0, -5);
        Assert.Equal(PageQuery.DefaultPage, defaults.Page);
        Assert.Equal(PageQuery.DefaultPageSize, defaults.PageSize);
        Assert.Equal(0, defaults.Skip);

        var capped = new PageQuery(3, 5000);
        Assert.Equal(3, capped.Page);
        Assert.Equal(PageQuery.MaxPageSize, capped.PageSize);
        Assert.Equal(400, capped.Skip);
    }

    [Fact]
    public void ParsesQueryAndWritesPaginationHeaders()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString("?page=2&pageSize=25");
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var paging = PageQuery.FromHttpContext(accessor);
        Assert.Equal(2, paging.Page);
        Assert.Equal(25, paging.PageSize);
        Assert.Equal(25, paging.Skip);

        PaginationExtensions.ApplyHeaders(httpContext.Response, paging, 51);
        Assert.Equal("51", httpContext.Response.Headers[PaginationExtensions.TotalCountHeader].ToString());
        Assert.Equal("2", httpContext.Response.Headers[PaginationExtensions.PageHeader].ToString());
        Assert.Equal("25", httpContext.Response.Headers[PaginationExtensions.PageSizeHeader].ToString());
        Assert.Equal("3", httpContext.Response.Headers[PaginationExtensions.TotalPagesHeader].ToString());
    }
}
