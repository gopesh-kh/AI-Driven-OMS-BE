using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class PurchaseOrderService(
    IPurchaseOrderRepository repository,
    IInventoryRepository inventoryRepository,
    IInventoryService inventoryService,
    IRuleRepository rules,
    Scope scope,
    TimeProvider clock) : IPurchaseOrderService
{
    internal static void ValidateReceipt(int ordered, int received, int quantity)
    {
        if (quantity <= 0)
        {
            throw new WorkflowError("Receipt quantity must be greater than zero.");
        }

        if ((long)received + quantity > ordered)
        {
            throw new WorkflowError(
                "Receipt exceeds ordered quantity at zero tolerance.",
                StatusCodes.Status409Conflict);
        }
    }

    internal static void ValidateReturn(int received, int returned, int quantity)
    {
        if (quantity <= 0)
        {
            throw new WorkflowError("Return quantity must be greater than zero.");
        }

        if ((long)returned + quantity > received)
        {
            throw new WorkflowError(
                "Return exceeds net received quantity.",
                StatusCodes.Status409Conflict);
        }
    }

    public Task<IEnumerable<PurchaseOrderView>> List(CancellationToken cancellationToken = default) =>
        repository.ListOrders(scope.Warehouse, cancellationToken);

    public async Task<Guid> Create(
        PurchaseOrderInput input,
        CancellationToken cancellationToken = default)
    {
        if (input.Reference == Guid.Empty)
        {
            throw new WorkflowError("A unique request reference is required.");
        }

        var existing = await repository.FindByReference(input.Reference, cancellationToken);
        if (existing is not null)
        {
            throw new WorkflowError("Duplicate purchase order reference.", StatusCodes.Status409Conflict);
        }

        var site = await repository.FindSite(input.SiteId, cancellationToken)
            ?? throw new WorkflowError("Site unavailable.", StatusCodes.Status404NotFound);
        scope.Demand(site.WarehouseId);
        _ = await repository.FindSupplier(input.SupplierId, cancellationToken)
            ?? throw new WorkflowError("Supplier unavailable.", StatusCodes.Status404NotFound);
        _ = await repository.FindProduct(input.ProductId, cancellationToken)
            ?? throw new WorkflowError("Product unavailable.", StatusCodes.Status404NotFound);

        var order = new PurchaseOrder
        {
            SupplierId = input.SupplierId,
            SiteId = site.Id,
            WarehouseId = site.WarehouseId,
            ProductId = input.ProductId,
            OrderedQuantity = input.Quantity,
            UnitPrice = decimal.Round(input.UnitPrice, 2),
            RequestReference = input.Reference,
            Status = PurchaseOrderStatus.Draft
        };
        repository.AddOrder(order);
        await repository.Save(cancellationToken);
        return order.Id;
    }

    public async Task Submit(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await RequireAuthorizedOrder(id, cancellationToken);
        if (order.Status != PurchaseOrderStatus.Draft)
        {
            throw new WorkflowError("Only draft orders can be submitted.", StatusCodes.Status409Conflict);
        }

        var rule = await rules.FindActiveRule(RuleKind.PoApprovalAmount, cancellationToken);
        var total = order.OrderedQuantity * order.UnitPrice;
        if (rule != null && RuleService.ExceedsThreshold(total, rule.Threshold))
        {
            var request = new ApprovalRequest
            {
                RuleKind = rule.Kind, RuleVersion = rule.RuleVersion, ReferenceId = order.Id,
                WarehouseId = order.WarehouseId, Value = total, Threshold = rule.Threshold,
                Reason = $"Purchase order total exceeds {rule.Kind} v{rule.RuleVersion}."
            };
            rules.AddApproval(request);
            order.ApprovalRequestId = request.Id;
        }
        order.Status = PurchaseOrderStatus.Submitted;
        await repository.Save(cancellationToken);
    }

    public async Task Approve(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await RequireAuthorizedOrder(id, cancellationToken);
        if (order.Status != PurchaseOrderStatus.Submitted)
        {
            throw new WorkflowError("Only submitted orders can be approved.", StatusCodes.Status409Conflict);
        }

        if (order.ApprovalRequestId is Guid requestId &&
            (await rules.FindApproval(requestId, cancellationToken))?.Status != ApprovalStatus.Approved)
        {
            throw new WorkflowError("Purchase threshold approval required.", StatusCodes.Status409Conflict);
        }
        order.Status = PurchaseOrderStatus.Approved;
        order.ApprovedBy = scope.Actor;
        order.ApprovedAt = clock.GetUtcNow();
        await repository.Save(cancellationToken);
    }

    public async Task MarkSent(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await RequireAuthorizedOrder(id, cancellationToken);
        if (order.Status != PurchaseOrderStatus.Approved)
        {
            throw new WorkflowError("Only approved orders can be marked as sent.", StatusCodes.Status409Conflict);
        }

        order.Status = PurchaseOrderStatus.Sent;
        order.SentAt = clock.GetUtcNow();
        await repository.Save(cancellationToken);
    }

    public Task<Guid> Receive(
        Guid id,
        ReceivePurchaseOrderInput input,
        CancellationToken cancellationToken = default) =>
        inventoryRepository.ExecuteAtomic(async () =>
        {
            var order = await RequireAuthorizedOrder(id, cancellationToken);
            if (order.Status is not (PurchaseOrderStatus.Sent or PurchaseOrderStatus.PartiallyReceived))
            {
                throw new WorkflowError("Order must be sent before receiving.", StatusCodes.Status409Conflict);
            }

            ValidateReceipt(order.OrderedQuantity, order.ReceivedQuantity, input.Quantity);
            var movementId = await inventoryService.Apply(
                new StockWrite(order.ProductId, order.SiteId, input.Quantity, input.Reference),
                "receipt");
            order.ReceivedQuantity += input.Quantity;
            order.Status = order.ReceivedQuantity == order.OrderedQuantity
                ? PurchaseOrderStatus.Received
                : PurchaseOrderStatus.PartiallyReceived;
            var supplier = await repository.FindSupplier(order.SupplierId, cancellationToken)
                ?? throw new WorkflowError("Supplier unavailable.", StatusCodes.Status409Conflict);
            var receivedAt = clock.GetUtcNow();
            repository.AddMetric(new SupplierDeliveryMetric
            {
                SupplierId = supplier.Id,
                RecordedAt = receivedAt,
                OnTime = order.SentAt?.AddDays(supplier.LeadTimeDays) >= receivedAt,
                CompleteQuantity = order.Status == PurchaseOrderStatus.Received
            });
            await repository.Save(cancellationToken);
            return movementId;
        }, cancellationToken);

    public Task<Guid> ReturnUnits(
        Guid id,
        ReturnPurchaseOrderInput input,
        CancellationToken cancellationToken = default) =>
        inventoryRepository.ExecuteAtomic(async () =>
        {
            var order = await RequireAuthorizedOrder(id, cancellationToken);
            ValidateReturn(order.ReceivedQuantity, order.ReturnedQuantity, input.Quantity);
            var movementId = await inventoryService.Apply(
                new StockWrite(order.ProductId, order.SiteId, input.Quantity, input.Reference),
                "return");
            order.ReturnedQuantity += input.Quantity;
            await repository.Save(cancellationToken);
            return movementId;
        }, cancellationToken);

    private async Task<PurchaseOrder> RequireAuthorizedOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await repository.FindOrder(id, cancellationToken)
            ?? throw new WorkflowError("Purchase order unavailable.", StatusCodes.Status404NotFound);
        scope.Demand(order.WarehouseId);
        return order;
    }
}
