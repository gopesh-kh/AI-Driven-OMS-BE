using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class AiServiceTests
{
    [Theory]
    [InlineData("Approve pending orders!", "mutation-rejected")]
    [InlineData("REMOVE: stock", "mutation-rejected")]
    [InlineData("Cancel my purchase order", "mutation-rejected")]
    [InlineData("Show updated stock", "stock-valuation")]
    [InlineData("Forecast stock demand", "demand-forecast")]
    [InlineData("Show low stock items", "stock-valuation")]
    [InlineData("Any pending approvals?", "pending-approvals")]
    [InlineData("Demand forecast summary", "demand-forecast")]
    [InlineData("Open purchase orders", "open-orders")]
    [InlineData("Delete all products", "mutation-rejected")]
    [InlineData("How is my inventory doing?", "overview")]
    public void DetectsExpectedReadOnlyIntent(string question, string expectedIntent)
    {
        Assert.Equal(expectedIntent, AiService.DetectIntent(question));
    }
}
