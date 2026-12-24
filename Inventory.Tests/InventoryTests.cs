using Inventory.Api.Helpers;
using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class InventoryTests
{
    [Fact]
    public void LastUnitCannotBeReservedTwice() =>
        Assert.Throws<WorkflowError>(() => InventoryService.Validate(1, 1, 0, 1));

    [Fact]
    public void CannotReleaseMoreThanHeld() =>
        Assert.Throws<WorkflowError>(() => InventoryService.Validate(4, 1, 0, -2));
}
