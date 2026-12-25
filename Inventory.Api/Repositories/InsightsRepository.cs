using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed partial class InsightsRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IInsightsRepository
{
    public Task<List<DemandHistory>> Demand(Guid? warehouse, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var start = now.AddDays(-364);
        var seasonalStart = now.AddDays(-392);
        var previous = now.AddDays(-56);
        var older = now.AddDays(-84);
        var midpoint = now.AddDays(-28);
        return (from movement in context.Movements.AsNoTracking()
                join product in context.Products.AsNoTracking() on movement.ProductId equals product.Id
                where movement.Reason == "ship" && movement.CreatedAt >= seasonalStart && movement.CreatedAt <= now
                    && (warehouse == null || movement.WarehouseId == warehouse)
                group movement by product.Sku into history
                orderby history.Sum(row => -(long)row.Delta) descending, history.Key
                select new DemandHistory(history.Key,
                    history.Sum(row => row.CreatedAt >= midpoint ? -(long)row.Delta : 0L),
                    history.Sum(row => row.CreatedAt >= previous && row.CreatedAt < midpoint ? -(long)row.Delta : 0L),
                    history.Sum(row => row.CreatedAt >= older && row.CreatedAt < previous ? -(long)row.Delta : 0L),
                    history.Sum(row => row.CreatedAt >= start && row.CreatedAt < start.AddDays(28) ? -(long)row.Delta : 0L),
                    history.Sum(row => row.CreatedAt >= seasonalStart && row.CreatedAt < start ? -(long)row.Delta : 0L)))
            .Take(5).ToListAsync(cancellationToken);
    }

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
            .Where(item => warehouseFilter == null || item.WarehouseId == warehouseFilter)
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

    public async Task<IEnumerable<AuditView>> ListAuditAsync(
        string? entity,
        CancellationToken cancellationToken = default) =>
        await context.History
            .AsNoTracking()
            .Where(entry => entity == null || entry.Entity == entity)
            .OrderByDescending(entry => entry.At)
            .Select(entry => new AuditView(
                entry.Id,
                entry.RecordId,
                entry.Entity,
                entry.Actor,
                entry.Action,
                entry.TraceId,
                entry.At))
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
            .ToListAsync(cancellationToken);
}
