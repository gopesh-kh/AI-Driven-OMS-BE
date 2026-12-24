using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class SupplierTests
{
    [Fact]
    public void ReturnsNullScoresWhenNoDeliveryDataExists()
    {
        var supplierId = Guid.NewGuid();
        var scorecard = SupplierService.ComputeScorecard(supplierId, 0, 0, 0);
        Assert.Equal(0, scorecard.TotalDeliveries);
        Assert.Null(scorecard.OnTimePercent);
        Assert.Null(scorecard.CompleteQuantityPercent);
        Assert.Null(scorecard.OverallScore);
    }

    [Fact]
    public void ComputesOnTimeCompleteAndOverallScores()
    {
        var supplierId = Guid.NewGuid();
        var scorecard = SupplierService.ComputeScorecard(supplierId, 4, 3, 2);
        Assert.Equal(75m, scorecard.OnTimePercent);
        Assert.Equal(50m, scorecard.CompleteQuantityPercent);
        Assert.Equal(62.5m, scorecard.OverallScore);
    }
}
