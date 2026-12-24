using System.Data;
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
        context.Set<Movement>()
            .AsNoTracking()
            .Where(row =>
                (warehouseFilter == null || row.WarehouseId == warehouseFilter) &&
                (productId == null || row.ProductId == productId) &&
                (asOf == null || row.CreatedAt <= asOf));

    public async Task<object> ListBalances(
        Guid? warehouseFilter,
        Guid? productId,
        DateTimeOffset? asOf,
        CancellationToken cancellationToken = default)
    {
        return await ScopedMovements(warehouseFilter, productId, asOf)
            .GroupBy(row => new { row.WarehouseId, row.SiteId, row.ProductId })
            .Select(group => new
            {
                group.Key.WarehouseId,
                group.Key.SiteId,
                group.Key.ProductId,
                OnHand = group.Sum(row => (long)row.Delta),
                Reserved = group.Sum(row => (long)row.Held),
                Available = group.Sum(row => (long)row.Delta - row.Held)
            })
            .OrderBy(row => row.SiteId)
            .ThenBy(row => row.ProductId)
            .Take(200)
            .ToListAsync(cancellationToken);
    }

    public async Task<object> ListLedger(
        Guid? warehouseFilter,
        Guid? productId,
        CancellationToken cancellationToken = default)
    {
        return await ScopedMovements(warehouseFilter, productId, null)
            .OrderByDescending(row => row.CreatedAt)
            .ThenBy(row => row.Id)
            .Take(200)
            .Select(row => new
            {
                row.ProductId,
                row.WarehouseId,
                row.SiteId,
                row.Delta,
                row.Held,
                row.Reason,
                row.Reference,
                row.CreatedAt,
                row.CreatedBy
            })
            .ToListAsync(cancellationToken);
    }

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Site>().AsNoTracking().SingleOrDefaultAsync(site => site.Id == id, cancellationToken);

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Set<Product>().AsNoTracking().SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<Movement?> FindMovementByReference(
        Guid reference,
        CancellationToken cancellationToken = default) =>
        context.Set<Movement>().SingleOrDefaultAsync(row => row.Reference == reference, cancellationToken);

    public Task<Balance?> FindBalance(
        Guid siteId,
        Guid productId,
        CancellationToken cancellationToken = default) =>
        context.Set<Balance>().SingleOrDefaultAsync(
            row => row.SiteId == siteId && row.ProductId == productId,
            cancellationToken);

    public void AddBalance(Balance balance) => context.Add(balance);

    public void AddMovement(Movement movement) => context.Add(movement);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);

    public async Task<T> ExecuteSerializable<T>(
        Func<Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        var token = cancellationToken == default
            ? accessor.HttpContext!.RequestAborted
            : cancellationToken;
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            token);
        var response = await operation();
        await transaction.CommitAsync(token);
        return response;
    }
}
