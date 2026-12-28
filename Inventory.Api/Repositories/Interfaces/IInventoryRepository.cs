using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IInventoryRepository
{
    Task<IEnumerable<BalanceView>> ListBalances(
        Guid? warehouseFilter,
        Guid? productId,
        DateTimeOffset? asOf,
        Guid? siteId,
        CancellationToken cancellationToken = default);
    Task<IEnumerable<LedgerView>> ListLedger(
        Guid? warehouseFilter,
        Guid? productId,
        CancellationToken cancellationToken = default);
    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    Task<Movement?> FindMovementByReference(Guid reference, CancellationToken cancellationToken = default);
    Task<Balance?> FindBalance(Guid siteId, Guid productId, CancellationToken cancellationToken = default);
    void AddBalance(Balance balance);
    void AddMovement(Movement movement);
    Task Save(CancellationToken cancellationToken = default);
    Task<T> ExecuteAtomic<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default);
}
