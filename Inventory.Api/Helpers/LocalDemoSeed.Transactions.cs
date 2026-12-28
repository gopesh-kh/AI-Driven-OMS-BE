using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Inventory.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

internal static partial class LocalDemoSeed
{
    private static async Task SeedTransactionsAsync(
        IServiceProvider services, InventoryContext inventory, DemoLocation[] sites, DemoCatalog catalog)
    {
        var rules = services.GetRequiredService<IRuleService>();
        if (!await inventory.RuleDefinitions.AsNoTracking().AnyAsync(row =>
            row.Kind == RuleKind.PoApprovalAmount && row.Active))
        {
            await rules.PublishRule(new RuleInput("PoApprovalAmount", 1_000m, "USD",
                "Purchase orders over $1,000 require administrator approval."));
        }
        if (!await inventory.RuleDefinitions.AsNoTracking().AnyAsync(row =>
            row.Kind == RuleKind.StockThreshold && row.Active))
        {
            await rules.PublishRule(new RuleInput("StockThreshold", 25m, "units",
                "Alert when available stock drops to or below 25 units."));
        }
        if (!await inventory.RuleDefinitions.AsNoTracking().AnyAsync(row =>
            row.Kind == RuleKind.CountVariancePercent && row.Active))
        {
            await rules.PublishRule(new RuleInput("CountVariancePercent", 10m, "%",
                "Cycle count variances above 10% require review."));
        }

        await SeedPurchasesAsync(services, inventory, sites, catalog);
        await SeedSalesAsync(services.GetRequiredService<IOperationsService>(), inventory, sites, catalog);
        await SeedWarehouseWorkAsync(services.GetRequiredService<IOperationsService>(), inventory, sites, catalog);
    }

    private static async Task SeedPurchasesAsync(
        IServiceProvider services, InventoryContext inventory, DemoLocation[] sites, DemoCatalog catalog)
    {
        var purchasing = services.GetRequiredService<IPurchaseOrderService>();
        var rules = services.GetRequiredService<IRuleService>();

        await PurchaseAsync("draft-mailers", 3, sites[2].Location, 120, 0, stage: "draft");
        await PurchaseAsync("draft-pens", 7, sites[0].SecondaryLocation, 80, 0, stage: "draft");
        await PurchaseAsync("pending-labels", 4, sites[1].Location, 600, 0, stage: "submit");
        await PurchaseAsync("pending-printers", 11, sites[0].SecondaryLocation, 18, 0, stage: "submit");
        await PurchaseAsync("approved-gloves", 8, sites[0].Location, 50, 0, stage: "approve");
        await PurchaseAsync("sent-scanners", 10, sites[2].Location, 12, 0, stage: "send");
        await PurchaseAsync("partial-tape", 0, sites[0].Location, 90, 35, stage: "receive");
        await PurchaseAsync("complete-paper", 2, sites[1].Location, 60, 60, returnUnits: 3, stage: "receive");

        async Task PurchaseAsync(string key, int productIndex, Guid location, int ordered, int received,
            int returnUnits = 0, string stage = "receive")
        {
            var reference = Reference($"purchase/{key}");
            var saved = await inventory.PurchaseOrders.AsNoTracking()
                .SingleOrDefaultAsync(row => row.RequestReference == reference);
            var product = ShowcaseProducts[productIndex];
            var unitPrice = decimal.Round(product.Price * 0.68m, 2);
            var id = saved?.Id ?? await purchasing.Create(new PurchaseOrderInput(
                catalog.Suppliers[productIndex % catalog.Suppliers.Length],
                location,
                catalog.Products[productIndex],
                ordered,
                unitPrice,
                reference));

            if (stage == "draft") return;
            if (saved is null || saved.Status == PurchaseOrderStatus.Draft)
                await purchasing.Submit(id);
            if (stage == "submit") return;

            var order = await inventory.PurchaseOrders.AsNoTracking().SingleAsync(row => row.Id == id);
            if (order.Status == PurchaseOrderStatus.Submitted)
            {
                if (order.ApprovalRequestId is Guid approvalId)
                {
                    var approval = await inventory.ApprovalRequests.AsNoTracking().SingleAsync(row => row.Id == approvalId);
                    if (approval.Status == ApprovalStatus.Pending)
                        await rules.Decide(approvalId, new ApprovalDecisionInput(true, "Approved during demo seed.", approval.RuleVersion));
                }
                await purchasing.Approve(id);
            }
            if (stage == "approve") return;

            order = await inventory.PurchaseOrders.AsNoTracking().SingleAsync(row => row.Id == id);
            if (order.Status is PurchaseOrderStatus.Submitted or PurchaseOrderStatus.Approved)
                await purchasing.MarkSent(id);
            if (stage == "send") return;

            var receipt = Reference($"receipt/{key}");
            if (received > 0 && !await inventory.Movements.AsNoTracking().AnyAsync(row => row.Reference == receipt))
                await purchasing.Receive(id, new ReceivePurchaseOrderInput(received, receipt));

            var returnReference = Reference($"purchase-return/{key}");
            if (returnUnits > 0 && !await inventory.Movements.AsNoTracking().AnyAsync(row => row.Reference == returnReference))
                await purchasing.ReturnUnits(id, new ReturnPurchaseOrderInput(returnUnits, returnReference));
        }
    }

    private static async Task SeedSalesAsync(
        IOperationsService operations, InventoryContext inventory, DemoLocation[] sites, DemoCatalog catalog)
    {
        (int ProductIdx, int SiteIdx, int Qty, bool Ship, int ReturnQty)[] orderSpecs =
        [
            (0, 1, 22, true, 2),
            (1, 0, 18, true, 0),
            (2, 1, 14, true, 0),
            (3, 2, 20, true, 0),
            (5, 0, 11, true, 0),
            (6, 1, 9, true, 0),
            (7, 2, 16, true, 0),
            (8, 0, 10, true, 0),
            (9, 1, 12, false, 0),
            (4, 0, 15, false, 0)
        ];

        for (var i = 0; i < orderSpecs.Length; i++)
        {
            var spec = orderSpecs[i];
            var location = spec.ProductIdx % 2 == 0
                ? sites[spec.SiteIdx].Location
                : sites[spec.SiteIdx].SecondaryLocation;
            var reference = Reference($"sales/order-{i}");
            var existing = await inventory.SalesOrders.AsNoTracking()
                .Where(row => row.RequestReference == reference)
                .Select(row => (Guid?)row.Id)
                .SingleOrDefaultAsync();
            var orderId = existing ?? Require(await operations.CreateOrder(new SalesOrderInput(
                catalog.Customers[i % catalog.Customers.Length],
                location,
                catalog.Products[spec.ProductIdx],
                spec.Qty,
                ShowcaseProducts[spec.ProductIdx].Price,
                reference,
                AllowBackorder: false)));

            if (!spec.Ship) continue;
            var order = await inventory.SalesOrders.AsNoTracking().SingleAsync(row => row.Id == orderId);
            if (order.Status == SalesOrderStatus.Reserved)
                Require(await operations.ChangeOrder(orderId, OrderAction.Ship, null));

            var returnRef = Reference($"sale-return/order-{i}");
            if (spec.ReturnQty > 0 && !await inventory.Movements.AsNoTracking().AnyAsync(row => row.Reference == returnRef))
                Require(await operations.ChangeOrder(orderId, OrderAction.Return, new OrderMovement(spec.ReturnQty, returnRef)));
        }
    }

    private static async Task SeedWarehouseWorkAsync(
        IOperationsService operations, InventoryContext inventory, DemoLocation[] sites, DemoCatalog catalog)
    {
        await TransferAsync("requested", 1, sites[0].SecondaryLocation, sites[2].SecondaryLocation, 10, "request");
        await TransferAsync("approved", 3, sites[2].SecondaryLocation, sites[1].SecondaryLocation, 12, "approve");
        await TransferAsync("in-transit", 5, sites[1].SecondaryLocation, sites[2].SecondaryLocation, 8, "dispatch");
        await TransferAsync("received", 2, sites[1].Location, sites[0].Location, 14, "receive");

        await CountAsync("pending-1", 1, sites[0].SecondaryLocation, 88, approve: false, "Shelf recount variance");
        await CountAsync("pending-2", 6, sites[1].Location, 112, approve: false, "Routine cycle count");
        await CountAsync("approved-1", 4, sites[0].Location, 102, approve: true, "Monthly stock check");
        await CountAsync("approved-2", 9, sites[2].SecondaryLocation, 96, approve: true, "Quarterly audit count");

        async Task TransferAsync(string key, int index, Guid from, Guid to, int quantity, string stage)
        {
            var reference = Reference($"transfer/{key}");
            var saved = await inventory.TransferOrders.AsNoTracking()
                .SingleOrDefaultAsync(row => row.RequestReference == reference);
            var id = saved?.Id ?? Require(await operations.CreateTransfer(
                new TransferInput(catalog.Products[index], from, to, quantity, reference)));

            if (stage == "request") return;
            if (saved is null || saved.Status == TransferStatus.Requested)
                Require(await operations.ApproveTransfer(id));
            if (stage == "approve") return;
            if (saved is null || saved.Status is TransferStatus.Requested or TransferStatus.Approved)
                Require(await operations.DispatchTransfer(id));
            if (stage == "dispatch") return;
            if (saved?.Status != TransferStatus.Received)
                Require(await operations.ReceiveTransfer(id, new ReceiveTransferInput(quantity, Reference($"transfer-receipt/{key}"))));
        }

        async Task CountAsync(string key, int index, Guid site, int counted, bool approve, string reason)
        {
            var reference = Reference($"count/{key}");
            var saved = await inventory.CycleCounts.AsNoTracking()
                .SingleOrDefaultAsync(row => row.RequestReference == reference);
            var id = saved?.Id ?? Require(await operations.CreateCount(
                new CycleCountInput(site, catalog.Products[index], counted, reason, reference)));
            if (approve && (saved is null || saved.Status == CountStatus.PendingApproval))
                Require(await operations.ApproveCount(id));
        }
    }
}
