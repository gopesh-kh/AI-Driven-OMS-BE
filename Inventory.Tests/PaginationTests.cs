using Inventory.Api.Dtos;

namespace Inventory.Tests;

public sealed class PaginationTests
{
    [Fact]
    public void ClampsPageAndPageSizeToSafeBounds()
    {
        var request = new PageRequest(Page: 0, PageSize: 9999);
        var (skip, take, safePage, safeSize) = request.Normalize();
        Assert.Equal(0, skip);
        Assert.Equal(200, take);
        Assert.Equal(1, safePage);
        Assert.Equal(200, safeSize);
    }

    [Fact]
    public void ComputesTotalPagesCorrectly()
    {
        var result = new PagedResult<string>(["a", "b"], TotalCount: 51, Page: 1, PageSize: 25);
        Assert.Equal(3, result.TotalPages);
    }
}
