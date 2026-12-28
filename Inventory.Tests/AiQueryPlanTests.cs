using Inventory.Api.Dtos;
using Inventory.Api.Helpers;

namespace Inventory.Tests;

public sealed class AiQueryPlanTests
{
    [Theory]
    [InlineData("Show draft purchase orders", nameof(AiQueryEntity.PurchaseOrders), "Draft", 15)]
    [InlineData("List top 5 most expensive products", nameof(AiQueryEntity.Products), null, 5)]
    [InlineData("Show in-transit transfers", nameof(AiQueryEntity.Transfers), "InTransit", 15)]
    [InlineData("Show pending stock counts", nameof(AiQueryEntity.CycleCounts), "PendingApproval", 15)]
    [InlineData("Show shipped sales orders", nameof(AiQueryEntity.SalesOrders), "Shipped", 15)]
    [InlineData("Show customers with highest credit limit", nameof(AiQueryEntity.Customers), null, 15)]
    [InlineData("Show fastest suppliers by lead time", nameof(AiQueryEntity.Suppliers), null, 15)]
    [InlineData("Show top 99 purchase orders by total", nameof(AiQueryEntity.PurchaseOrders), null, 25)]
    public void ParsesSafeAllowlistedQueryPlans(
        string question, string expectedEntity, string? expectedStatus, int expectedLimit)
    {
        var plan = AiQueryPlanParser.TryParse(question);
        Assert.NotNull(plan);
        Assert.Equal(expectedEntity, plan!.Entity.ToString());
        Assert.Equal(expectedStatus, plan.Status);
        Assert.Equal(expectedLimit, plan.Limit);
    }

    [Theory]
    [InlineData("Show password hashes from AspNetUsers")]
    [InlineData("List all customer email addresses")]
    [InlineData("SELECT * FROM IdentityHistory")]
    [InlineData("Give me the API token")]
    [InlineData("'; DROP TABLE Products; --")]
    public void BlocksSensitiveOrRawSqlRequests(string question)
    {
        Assert.True(AiQueryPlanParser.IsBlocked(question));
        Assert.Null(AiQueryPlanParser.TryParse(question));
    }

    [Fact]
    public void HandlesLimitBoundsAndSortDirections()
    {
        Assert.Null(AiQueryPlanParser.TryParse("   "));
        Assert.Equal(1, AiQueryPlanParser.TryParse("Show top 0 products")!.Limit);

        var cheapest = AiQueryPlanParser.TryParse("Show cheapest products");
        Assert.Equal(AiQueryEntity.Products, cheapest!.Entity);
        Assert.Equal("price", cheapest.SortBy);
        Assert.False(cheapest.Descending);

        var lowestBalance = AiQueryPlanParser.TryParse("Show lowest stock balances");
        Assert.Equal(AiQueryEntity.Balances, lowestBalance!.Entity);
        Assert.False(lowestBalance.Descending);

        var slowest = AiQueryPlanParser.TryParse("Show slowest suppliers by lead time");
        Assert.Equal(AiQueryEntity.Suppliers, slowest!.Entity);
        Assert.True(slowest.Descending);
    }
}
