using Inventory.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed partial class InsightsRepository
{
    public async Task<List<ActivityRow>> Activity(Guid? warehouse, DateTimeOffset now, int days, CancellationToken token)
    {
        var start = now.AddDays(-days);
        var movements = context.Movements.AsNoTracking()
            .Where(row => row.CreatedAt <= now && (warehouse == null || row.WarehouseId == warehouse))
            .GroupBy(row => new { row.WarehouseId, row.ProductId })
            .Select(group => new
            {
                group.Key.WarehouseId, group.Key.ProductId,
                Opening = group.Sum(row => row.CreatedAt < start ? (long)row.Delta : 0L),
                Closing = group.Sum(row => (long)row.Delta),
                Available = group.Sum(row => (long)row.Delta - row.Held),
                Received = group.Sum(row => row.CreatedAt >= start && row.Delta > 0 ? (long)row.Delta : 0L),
                Outbound = group.Sum(row => row.CreatedAt >= start && row.Delta < 0 ? -(long)row.Delta : 0L),
                Shipped = group.Sum(row => row.CreatedAt >= start && row.Reason == "ship" ? -(long)row.Delta : 0L),
                LastReceipt = group.Max(row => row.Delta > 0 ? (DateTimeOffset?)row.CreatedAt : null)
            });
        return await (from row in movements
            join product in context.Products on row.ProductId equals product.Id
            join limit in context.StockLimits on new { row.WarehouseId, row.ProductId }
                equals new { limit.WarehouseId, limit.ProductId } into limits
            from threshold in limits.DefaultIfEmpty()
            orderby row.Shipped descending, product.Sku, row.WarehouseId
            select new ActivityRow(row.WarehouseId, product.Sku, row.Opening, row.Closing, row.Received,
                row.Outbound, row.Shipped, EF.Functions.DateDiffDay(row.LastReceipt, now),
                row.Opening + row.Closing == 0 ? null : decimal.Round(2m * row.Shipped / (row.Opening + row.Closing), 3),
                row.Available, threshold == null ? null : threshold.Reorder)).ToListAsync(token);
    }

    public Task<List<SupplierActivity>> SupplierActivity(Guid? warehouse, DateTimeOffset start, CancellationToken token) =>
        (from order in context.PurchaseOrders.AsNoTracking()
         join supplier in context.Suppliers on order.SupplierId equals supplier.Id
         where order.SentAt >= start && (warehouse == null || order.WarehouseId == warehouse)
         group order by new {supplier.Id, supplier.Name} into orders
         orderby orders.Key.Name
         select new SupplierActivity(orders.Key.Name, orders.Sum(order => (long)order.OrderedQuantity),
             orders.Sum(order => (long)order.ReceivedQuantity), orders.Sum(order => (long)order.ReturnedQuantity)))
        .ToListAsync(token);
}
