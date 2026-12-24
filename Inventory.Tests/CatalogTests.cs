using Inventory.Api.Services;
using Inventory.Api.Helpers;
namespace Inventory.Tests;

public sealed class CatalogTests
{
    [Fact] public void NormalizesSku() => Assert.Equal("SKU-1", CatalogService.Normalize(" sku-1 "));
    [Fact] public void RejectsInvertedLevels() => Assert.Throws<WorkflowError>(() => CatalogService.Validate(4, 3, 8));
}
