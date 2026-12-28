using Inventory.Api.Constants;
using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed partial class InsightsRepository
{
    public async Task<List<AiSellerFact>> TopSellers(Guid? warehouse, DateTimeOffset now, CancellationToken token)
    {
        var start = now.AddDays(-AiContextLimits.SalesWindowDays);
        var rows = await (
            from movement in context.Movements.AsNoTracking()
            join product in context.Products on movement.ProductId equals product.Id
            where movement.Reason == "ship" && movement.Delta < 0
                && movement.CreatedAt >= start && movement.CreatedAt <= now
                && (warehouse == null || movement.WarehouseId == warehouse)
            group movement by new { product.Sku, product.Name } into sales
            select new
            {
                sales.Key.Sku,
                sales.Key.Name,
                Shipped = sales.Sum(movement => -(long)movement.Delta)
            })
            .OrderByDescending(row => row.Shipped)
            .ThenBy(row => row.Sku)
            .Take(AiContextLimits.TopSellersRows)
            .ToListAsync(token);
        return rows.Select(row => new AiSellerFact(row.Sku, row.Name, row.Shipped)).ToList();
    }

    public async Task<List<AiStockFact>> ReorderStock(
        Guid? warehouse, DateTimeOffset now, string question, CancellationToken token)
    {
        var start = now.AddDays(-AiContextLimits.StockWindowDays);
        var rows = await (
            from limit in context.StockLimits.AsNoTracking()
            join product in context.Products on limit.ProductId equals product.Id
            join site in context.Sites on limit.WarehouseId equals site.Id
            where warehouse == null || limit.WarehouseId == warehouse
            select new
            {
                product.Sku,
                product.Name,
                Warehouse = site.Name,
                SiteId = site.Id,
                limit.Reorder,
                Mentioned = question.Contains(product.Sku) || question.Contains(product.Name),
                OnHand = context.Balances
                    .Where(row => row.ProductId == limit.ProductId && row.WarehouseId == limit.WarehouseId)
                    .Sum(row => (long)row.OnHand),
                Reserved = context.Balances
                    .Where(row => row.ProductId == limit.ProductId && row.WarehouseId == limit.WarehouseId)
                    .Sum(row => (long)row.Reserved),
                Shipped = context.Movements
                    .Where(row => row.ProductId == limit.ProductId && row.WarehouseId == limit.WarehouseId
                        && row.Reason == "ship" && row.Delta < 0 && row.CreatedAt >= start && row.CreatedAt <= now)
                    .Sum(row => -(long)row.Delta),
                Incoming = context.PurchaseOrders
                    .Where(row => row.ProductId == limit.ProductId && row.WarehouseId == limit.WarehouseId
                        && (row.Status == PurchaseOrderStatus.Sent || row.Status == PurchaseOrderStatus.PartiallyReceived))
                    .Sum(row => (long)row.OrderedQuantity - row.ReceivedQuantity)
            })
            .Where(row => row.Mentioned || row.OnHand - row.Reserved <= row.Reorder)
            .OrderByDescending(row => row.Mentioned)
            .ThenBy(row => row.OnHand - row.Reserved - row.Reorder)
            .ThenBy(row => row.Sku)
            .ThenBy(row => row.SiteId)
            .Take(AiContextLimits.DetailRows)
            .ToListAsync(token);

        return rows
            .Select(row => new AiStockFact(
                row.Sku, row.Name, row.Warehouse, row.OnHand, row.Reserved, row.Reorder, row.Shipped, row.Incoming))
            .ToList();
    }

    public Task<List<AiDeliveryFact>> OutstandingDeliveries(Guid? warehouse, CancellationToken token) =>
        (from order in context.PurchaseOrders.AsNoTracking()
         join product in context.Products on order.ProductId equals product.Id
         join supplier in context.Suppliers on order.SupplierId equals supplier.Id
         join site in context.Sites on order.WarehouseId equals site.Id
         where (warehouse == null || order.WarehouseId == warehouse)
             && (order.Status == PurchaseOrderStatus.Sent || order.Status == PurchaseOrderStatus.PartiallyReceived)
             && order.SentAt.HasValue && order.ReceivedQuantity < order.OrderedQuantity
         orderby order.SentAt!.Value.AddDays(supplier.LeadTimeDays), order.Id
         select new AiDeliveryFact(supplier.Name, product.Sku, site.Name, order.OrderedQuantity,
             order.ReceivedQuantity, order.SentAt!.Value, supplier.LeadTimeDays))
        .Take(AiContextLimits.DetailRows).ToListAsync(token);
}
