using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Tests;

public sealed class ForecastTests
{
    [Theory]
    [InlineData(80, 3.75)]
    [InlineData(200, 13.75)]
    [InlineData(0, 5)]
    public void BacktestUsesOnlySeasonalWindowsAvailableBeforeHoldout(int baseline, double expected)
    {
        var row = new DemandHistory("Seasonal", 40, 30, 20, 200, 100, baseline);
        Assert.Equal((decimal)expected, DemandForecast.AbsoluteError(row));
        Assert.Equal(DemandForecast.AbsoluteError(row), DemandForecast.AbsoluteError(row with { YearAgo = 0 }));
    }

    [Fact]
    public void HoldoutAndSeasonalPredictionUseSeparateWindows()
    {
        var row = new DemandHistory("Test", 40, 30, 20, 200, 100);
        Assert.Equal(5m, DemandForecast.AbsoluteError(row));
        Assert.Equal(56.25m, DemandForecast.Units(row, 28));
        Assert.Equal(14.06m, DemandForecast.Units(row, 7));
        Assert.Null(DemandForecast.AbsoluteError(row with { Older = 0 }));
        Assert.Equal(0m, DemandForecast.Units(row with { Recent = 0 }, 7));
    }
}
