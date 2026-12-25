using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Tests;

public sealed class ForecastTests
{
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
