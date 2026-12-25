using Inventory.Api.Helpers;
using Inventory.Api.Services;
using Record = Inventory.Api.Persistence.Record;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Tests;

public sealed class BoundaryRegressionTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void MissingWarehouseFailsClosed(string? claim) =>
        Assert.Equal(403, Assert.Throws<WorkflowError>(() => Scope.RequireWarehouse(claim)).Status);

    [Theory]
    [InlineData("=1+2")]
    [InlineData(" -1")]
    [InlineData("+cmd")]
    [InlineData("@SUM(A1)")]
    [InlineData("\t=42")]
    public void SpreadsheetCommandsAreExportedAsText(string input) =>
        Assert.Equal("\"'" + input + "\"", InsightsService.EscapeCsv(input));

    [Fact]
    public void ExtremePageCannotWrapIntoNegativeOffset() =>
        Assert.Equal(int.MaxValue, new PageQuery(int.MaxValue, 200).Skip);

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    public void EmptyNamesCannotBeSaved(string value) =>
        Assert.Throws<WorkflowError>(() => Lookup.Name(value));

    [Fact]
    public void LongNamesAreRejectedAtBoundary()
    {
        Assert.Equal(100, Lookup.Name(new string('x', 100)).Length);
        Assert.Throws<WorkflowError>(() => Lookup.Name(new string('x', 101)));
    }

    [Fact]
    public void FullStockCannotOverflowOrBecomeNegative()
    {
        InventoryService.Validate(int.MaxValue, 0, 0, int.MaxValue);
        Assert.Throws<WorkflowError>(() => InventoryService.Validate(int.MaxValue, 0, 1, 0));
        Assert.Throws<WorkflowError>(() => InventoryService.Validate(1, 1, -1, 0));
    }

    [Fact]
    public void NumericRuleNamesAreNotPublicContracts() =>
        Assert.Throws<WorkflowError>(() => RuleService.ParseKind("0"));

    [Fact]
    public void EqualThresholdsAreValidButReversedMaximumIsNot()
    {
        CatalogService.Validate(0, 0, 0);
        Assert.Throws<WorkflowError>(() => CatalogService.Validate(0, 1, 0));
    }

    [Fact]
    public void PurchaseMathUsesWideTotals()
    {
        Assert.Throws<WorkflowError>(() => PurchaseOrderService.ValidateReceipt(int.MaxValue, int.MaxValue, 1));
        Assert.Throws<WorkflowError>(() => PurchaseOrderService.ValidateReturn(int.MaxValue, int.MaxValue, 1));
    }

    [Theory]
    [InlineData("Report summary", "overview")]
    [InlineData(" PO ", "open-orders")]
    [InlineData("UPDATE stock", "mutation-rejected")]
    public void IntentUsesWholePurchaseAbbreviation(string input, string expected) =>
        Assert.Equal(expected, AiService.DetectIntent(input));

    [Fact]
    public void ControllerAndServiceConstructorsRespectBoundaries()
    {
        var types = typeof(Inventory.Api.Program).Assembly.GetTypes();
        foreach (var type in types.Where(type => type.IsClass && !type.IsNested))
        {
            var controller = typeof(ControllerBase).IsAssignableFrom(type);
            if (!controller && type.Namespace != "Inventory.Api.Services") continue;
            foreach (var dependency in type.GetConstructors().SelectMany(constructor => constructor.GetParameters()))
            {
                Assert.False(typeof(DbContext).IsAssignableFrom(dependency.ParameterType), type.Name);
                if (controller) Assert.DoesNotContain("Repositories", dependency.ParameterType.Namespace ?? string.Empty);
            }
        }
    }

    [Fact]
    public void EveryBusinessRecordHasAConcurrencyTokenAndSoftDeleteFilter()
    {
        using var db = new Inventory.Api.InventoryContext(new DbContextOptionsBuilder<Inventory.Api.InventoryContext>()
            .UseSqlServer("Server=localhost;Database=NeverOpened").Options);
        var records = db.Model.GetEntityTypes().Where(entity => typeof(Record).IsAssignableFrom(entity.ClrType)).ToList();
        Assert.NotEmpty(records);
        Assert.All(records, entity =>
        {
            Assert.True(entity.FindProperty(nameof(Record.Version))!.IsConcurrencyToken);
            Assert.NotEmpty(entity.GetDeclaredQueryFilters());
        });
    }
}
