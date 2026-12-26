using Inventory.Api.Dtos;
using System.Data;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class InventoryRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : IInventoryRepository
{
    private IQueryable<Movement> ScopedMovements(
        Guid? warehouseFilter,
        Guid? productId,
        DateTimeOffset? asOf) =>
        context.Movements
            .AsNoTracking()
            .Where(row =>
                (warehouseFilter == null || row.WarehouseId == warehouseFilter) &&
                (productId == null || row.ProductId == productId) &&
                (asOf == null || row.CreatedAt <= asOf));

    public async Task<IEnumerable<BalanceView>> ListBalances(
        Guid? warehouseFilter,
        Guid? productId,
        DateTimeOffset? asOf,
        Guid? siteId,
        CancellationToken cancellationToken = default)
    {
        return await ScopedMovements(warehouseFilter, productId, asOf)
            .Where(row => siteId == null || row.SiteId == siteId)
            .GroupBy(row => new { row.WarehouseId, row.SiteId, row.ProductId })
            .OrderBy(group => group.Key.SiteId)
            .ThenBy(group => group.Key.ProductId)
            .Select(group => new BalanceView(
                group.Key.WarehouseId,
                group.Key.SiteId,
                group.Key.ProductId,
                group.Sum(row => (long)row.Delta),
                group.Sum(row => (long)row.Held),
                group.Sum(row => (long)row.Delta - row.Held)))
            .ToPagedListAsync(accessor, cancellationToken);
    }

    public async Task<IEnumerable<LedgerView>> ListLedger(
        Guid? warehouseFilter,
        Guid? productId,
        CancellationToken cancellationToken = default)
    {
        return await ScopedMovements(warehouseFilter, productId, null)
            .OrderByDescending(row => row.CreatedAt)
            .ThenBy(row => row.Id)
            .Select(row => new LedgerView(
                row.ProductId,
                row.WarehouseId,
                row.SiteId,
                row.Delta,
                row.Held,
                row.Reason,
                row.Reference,
                row.CreatedAt,
                row.CreatedBy))
            .ToPagedListAsync(accessor, cancellationToken);
    }

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Sites.AsNoTracking().SingleOrDefaultAsync(site => site.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Products.AsNoTracking().SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<Movement?> FindMovementByReference(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.Movements.SingleOrDefaultAsync(row => row.Reference == reference, cancellationToken);

    public Task<Balance?> FindBalance(
        Guid siteId,
        Guid productId,
        CancellationToken cancellationToken = default) =>
        context.Balances.SingleOrDefaultAsync(
            row => row.SiteId == siteId && row.ProductId == productId,
            cancellationToken);

    public void AddBalance(Balance balance) => context.Add(balance);

    public void AddMovement(Movement movement) => context.Add(movement);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);

    public async Task<T> ExecuteAtomic<T>(
        Func<Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        var token = cancellationToken == default
            ? accessor.HttpContext!.RequestAborted
            : cancellationToken;
        // Row versions protect balance and order updates. Unique references prevent double posting without range-lock upgrades.
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            token);
        var response = await operation();
        await transaction.CommitAsync(token);
        return response;
    }
}
