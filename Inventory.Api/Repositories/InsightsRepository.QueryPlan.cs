using System.Globalization;
using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed partial class InsightsRepository
{
    public async Task<AiDataTable> RunQueryPlanAsync(
        AiQueryPlan plan,
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(plan.Limit, 1, 25);
        var culture = CultureInfo.InvariantCulture;

        switch (plan.Entity)
        {
            case AiQueryEntity.Products:
            {
                var query = context.Products.AsNoTracking();
                query = plan.SortBy == "price"
                    ? (plan.Descending ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price))
                    : query.OrderBy(p => p.Name);
                var rows = await query.Take(limit)
                    .Select(p => new { p.Sku, p.Name, p.Category, p.Unit, p.Price })
                    .ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Products",
                    ["SKU", "Product", "Category", "Unit", "Price"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Sku, r.Name, r.Category, r.Unit, $"${r.Price:N2}"]).ToList(),
                    $"Showing up to {limit} active catalog products.");
            }

            case AiQueryEntity.Balances:
            {
                var query =
                    from b in context.Balances.AsNoTracking()
                    join p in context.Products on b.ProductId equals p.Id
                    join s in context.Sites on b.WarehouseId equals s.Id
                    where warehouseFilter == null || b.WarehouseId == warehouseFilter
                    select new { p.Sku, p.Name, Warehouse = s.Name, b.OnHand, b.Reserved, Available = b.OnHand - b.Reserved };
                query = plan.Descending
                    ? query.OrderByDescending(r => r.Available)
                    : query.OrderBy(r => r.Available);
                var rows = await query.Take(limit).ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Stock balances",
                    ["SKU", "Product", "Warehouse", "On hand", "Reserved", "Available"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Sku, r.Name, r.Warehouse, r.OnHand.ToString(culture), r.Reserved.ToString(culture), r.Available.ToString(culture)]).ToList(),
                    $"Scoped to your authorized warehouse{(warehouseFilter.HasValue ? "" : "s")}.");
            }

            case AiQueryEntity.PurchaseOrders:
            {
                var query =
                    from po in context.PurchaseOrders.AsNoTracking()
                    join p in context.Products on po.ProductId equals p.Id
                    join sup in context.Suppliers on po.SupplierId equals sup.Id
                    join s in context.Sites on po.WarehouseId equals s.Id
                    where warehouseFilter == null || po.WarehouseId == warehouseFilter
                    select new { po.Status, Supplier = sup.Name, p.Sku, Warehouse = s.Name, po.OrderedQuantity, po.ReceivedQuantity, TotalAmount = po.UnitPrice * po.OrderedQuantity };
                if (plan.Status is { Length: > 0 } status && Enum.TryParse<PurchaseOrderStatus>(status, true, out var parsedStatus))
                    query = query.Where(r => r.Status == parsedStatus);
                query = plan.SortBy == "total"
                    ? (plan.Descending ? query.OrderByDescending(r => r.TotalAmount) : query.OrderBy(r => r.TotalAmount))
                    : (plan.Descending ? query.OrderByDescending(r => r.OrderedQuantity) : query.OrderBy(r => r.OrderedQuantity));
                var rows = await query.Take(limit).ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Purchase orders",
                    ["Supplier", "SKU", "Warehouse", "Ordered", "Received", "Total", "Status"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Supplier, r.Sku, r.Warehouse, r.OrderedQuantity.ToString(culture), r.ReceivedQuantity.ToString(culture), $"${r.TotalAmount:N2}", r.Status.ToString()]).ToList(),
                    plan.Status is null ? "All authorized purchase orders." : $"Filtered by status: {plan.Status}.");
            }

            case AiQueryEntity.SalesOrders:
            {
                var query =
                    from so in context.SalesOrders.AsNoTracking()
                    join p in context.Products on so.ProductId equals p.Id
                    join c in context.Customers on so.CustomerId equals c.Id
                    join s in context.Sites on so.WarehouseId equals s.Id
                    where warehouseFilter == null || so.WarehouseId == warehouseFilter
                    select new { so.Status, Customer = c.Name, p.Sku, Warehouse = s.Name, so.OrderedQuantity, so.ShippedQuantity, TotalAmount = so.UnitPrice * so.OrderedQuantity };
                if (plan.Status is { Length: > 0 } status && Enum.TryParse<SalesOrderStatus>(status, true, out var parsedStatus))
                    query = query.Where(r => r.Status == parsedStatus);
                query = plan.SortBy == "total"
                    ? (plan.Descending ? query.OrderByDescending(r => r.TotalAmount) : query.OrderBy(r => r.TotalAmount))
                    : (plan.Descending ? query.OrderByDescending(r => r.OrderedQuantity) : query.OrderBy(r => r.OrderedQuantity));
                var rows = await query.Take(limit).ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Sales orders",
                    ["Customer", "SKU", "Warehouse", "Ordered", "Shipped", "Total", "Status"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Customer ?? "Customer", r.Sku, r.Warehouse, r.OrderedQuantity.ToString(culture), r.ShippedQuantity.ToString(culture), $"${r.TotalAmount:N2}", r.Status.ToString()]).ToList(),
                    plan.Status is null ? "All authorized sales orders." : $"Filtered by status: {plan.Status}.");
            }

            case AiQueryEntity.Transfers:
            {
                var query =
                    from t in context.TransferOrders.AsNoTracking()
                    join p in context.Products on t.ProductId equals p.Id
                    join src in context.Sites on t.SourceWarehouseId equals src.Id
                    join dst in context.Sites on t.DestinationWarehouseId equals dst.Id
                    where warehouseFilter == null || t.SourceWarehouseId == warehouseFilter || t.DestinationWarehouseId == warehouseFilter
                    select new { t.Status, p.Sku, From = src.Name, To = dst.Name, t.RequestedQuantity, t.DispatchedQuantity, t.ReceivedQuantity };
                if (plan.Status is { Length: > 0 } status && Enum.TryParse<TransferStatus>(status, true, out var parsedStatus))
                    query = query.Where(r => r.Status == parsedStatus);
                query = plan.Descending
                    ? query.OrderByDescending(r => r.RequestedQuantity)
                    : query.OrderBy(r => r.RequestedQuantity);
                var rows = await query.Take(limit).ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Transfers",
                    ["SKU", "From", "To", "Requested", "Dispatched", "Received", "Status"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Sku, r.From, r.To, r.RequestedQuantity.ToString(culture), r.DispatchedQuantity.ToString(culture), r.ReceivedQuantity.ToString(culture), r.Status.ToString()]).ToList(),
                    plan.Status is null ? "All authorized transfers." : $"Filtered by status: {plan.Status}.");
            }

            case AiQueryEntity.CycleCounts:
            {
                var query =
                    from c in context.CycleCounts.AsNoTracking()
                    join p in context.Products on c.ProductId equals p.Id
                    join s in context.Sites on c.WarehouseId equals s.Id
                    where warehouseFilter == null || c.WarehouseId == warehouseFilter
                    select new { c.Status, p.Sku, Warehouse = s.Name, c.SnapshotQuantity, c.CountedQuantity, c.VarianceQuantity, c.Reason };
                if (plan.Status is { Length: > 0 } status && Enum.TryParse<CountStatus>(status, true, out var parsedStatus))
                    query = query.Where(r => r.Status == parsedStatus);
                query = plan.Descending
                    ? query.OrderByDescending(r => Math.Abs(r.VarianceQuantity))
                    : query.OrderBy(r => Math.Abs(r.VarianceQuantity));
                var rows = await query.Take(limit).ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Stock counts",
                    ["SKU", "Warehouse", "Snapshot", "Counted", "Variance", "Status"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Sku, r.Warehouse, r.SnapshotQuantity.ToString(culture), r.CountedQuantity.ToString(culture), r.VarianceQuantity.ToString(culture), r.Status.ToString()]).ToList(),
                    plan.Status is null ? "All authorized stock counts." : $"Filtered by status: {plan.Status}.");
            }

            case AiQueryEntity.Customers:
            {
                var query = context.Customers.AsNoTracking();
                query = plan.Descending
                    ? query.OrderByDescending(c => c.CreditLimit)
                    : query.OrderBy(c => c.CreditLimit);
                var rows = await query.Take(limit)
                    .Select(c => new { c.Name, c.CreditLimit, c.Active })
                    .ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Customers",
                    ["Customer", "Credit limit", "Active"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Name ?? "Customer", $"${r.CreditLimit:N2}", r.Active ? "Yes" : "No"]).ToList(),
                    "Contact details are omitted for privacy.");
            }

            case AiQueryEntity.Suppliers:
            {
                var query = context.Suppliers.AsNoTracking();
                query = plan.Descending
                    ? query.OrderByDescending(s => s.LeadTimeDays)
                    : query.OrderBy(s => s.LeadTimeDays);
                var rows = await query.Take(limit)
                    .Select(s => new { s.Name, s.LeadTimeDays })
                    .ToListAsync(cancellationToken);
                return new AiDataTable(
                    "Suppliers",
                    ["Supplier", "Lead time (days)"],
                    rows.Select(r => (IReadOnlyList<string?>)[r.Name, r.LeadTimeDays.ToString(culture)]).ToList(),
                    "Contact details are omitted for privacy.");
            }

            default:
                return new AiDataTable("Results", [], [], "No records available.");
        }
    }
}
