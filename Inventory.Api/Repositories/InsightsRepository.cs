using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class InsightsRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IInsightsRepository
{
    public async Task<DashboardSummary> GetDashboardAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default)
    {
        var balances = await context.Balances
            .AsNoTracking()
            .Where(row => warehouseFilter == null || row.WarehouseId == warehouseFilter)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                OnHand = group.Sum(row => (long)row.OnHand),
                Reserved = group.Sum(row => (long)row.Reserved)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var onHand = balances?.OnHand ?? 0;
        var reserved = balances?.Reserved ?? 0;
        var activeProducts = await context.Products.AsNoTracking().CountAsync(cancellationToken);
        var activeSuppliers = await context.Suppliers
            .AsNoTracking()
            .CountAsync(supplier => supplier.Active, cancellationToken);
        var pendingApprovals = await context.ApprovalRequests
            .AsNoTracking()
            .CountAsync(item => item.Status == ApprovalStatus.Pending, cancellationToken);
        var openPos = await context.PurchaseOrders
            .AsNoTracking()
            .CountAsync(
                order => (warehouseFilter == null || order.WarehouseId == warehouseFilter)
                    && order.Status != PurchaseOrderStatus.Received,
                cancellationToken);
        var inTransit = await context.TransferOrders
            .AsNoTracking()
            .CountAsync(
                transfer => (warehouseFilter == null
                    || transfer.SourceWarehouseId == warehouseFilter
                    || transfer.DestinationWarehouseId == warehouseFilter)
                    && transfer.Status == TransferStatus.InTransit,
                cancellationToken);
        var openOrders = await context.SalesOrders
            .AsNoTracking()
            .CountAsync(
                order => (warehouseFilter == null || order.WarehouseId == warehouseFilter)
                    && order.Status != SalesOrderStatus.Shipped
                    && order.Status != SalesOrderStatus.Cancelled,
                cancellationToken);

        return new DashboardSummary(
            onHand,
            reserved,
            onHand - reserved,
            activeProducts,
            activeSuppliers,
            pendingApprovals,
            openPos,
            inTransit,
            openOrders);
    }

    public async Task<object> ListAuditAsync(
        string? entity,
        CancellationToken cancellationToken = default) =>
        await context.History
            .AsNoTracking()
            .Where(entry => entity == null || entry.Entity == entity)
            .OrderByDescending(entry => entry.At)
            .Select(entry => new
            {
                entry.Id,
                entry.RecordId,
                entry.Entity,
                entry.Actor,
                entry.Action,
                entry.TraceId,
                entry.At
            })
            .ToPagedListAsync(accessor, cancellationToken);

    public async Task<List<ValuationReportRow>> GetValuationReportAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default) =>
        await (
            from balance in context.Balances.AsNoTracking()
            join product in context.Products.AsNoTracking() on balance.ProductId equals product.Id
            where warehouseFilter == null || balance.WarehouseId == warehouseFilter
            orderby product.Sku, balance.WarehouseId
            select new ValuationReportRow(
                balance.WarehouseId,
                balance.ProductId,
                product.Sku,
                product.Name,
                balance.OnHand,
                product.Price,
                balance.OnHand * product.Price))
            .Take(500)
            .ToListAsync(cancellationToken);
}
