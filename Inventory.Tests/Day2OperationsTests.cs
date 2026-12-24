using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class Day2OperationsTests
{
    [Fact]
    public void RejectsSameSiteTransferAndTracksDiscrepancy()
    {
        var site = Guid.NewGuid();
        Assert.True(OperationsService.IsSameSite(site, site));
        Assert.False(OperationsService.IsSameSite(site, Guid.NewGuid()));
        Assert.Equal(1, OperationsService.ComputeDiscrepancy(5, 4));
        Assert.Equal(0, OperationsService.ComputeDiscrepancy(5, 5));
    }

    [Fact]
    public void EnforcesCreditLimitAndComputesCountVariance()
    {
        Assert.True(OperationsService.ExceedsCreditLimit(1000.01m, 1000m));
        Assert.False(OperationsService.ExceedsCreditLimit(1000m, 1000m));
        Assert.Equal(-2, OperationsService.ComputeVariance(10, 8));
        Assert.Equal(3, OperationsService.ComputeVariance(10, 13));
    }

    [Fact]
    public void EscapesCsvValuesSafely()
    {
        Assert.Equal("\"Pro Laptop 14\"\"\"", InsightsService.EscapeCsv("Pro Laptop 14\""));
    }
}
