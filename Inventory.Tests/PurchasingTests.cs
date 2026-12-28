using Inventory.Api.Helpers;
using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class PurchasingTests
{
    [Fact]
    public void AcceptsPartialReceiptsUpToOrderedQuantity()
    {
        PurchaseOrderService.ValidateReceipt(10, 0, 6);
        PurchaseOrderService.ValidateReceipt(10, 6, 4);
    }

    [Fact]
    public void RejectsExcessReceiptAtZeroTolerance()
    {
        Assert.Throws<WorkflowError>(() => PurchaseOrderService.ValidateReceipt(10, 6, 5));
    }

    [Fact]
    public void AcceptsReturnUpToNetReceivedAndRejectsExcess()
    {
        PurchaseOrderService.ValidateReturn(10, 0, 2);
        Assert.Throws<WorkflowError>(() => PurchaseOrderService.ValidateReturn(10, 2, 9));
    }
}
