using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IOperationsRepository
{
    Task<object> ListTransfers(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<TransferOrder?> FindTransfer(Guid id, CancellationToken cancellationToken = default);
    Task<bool> TransferReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddTransfer(TransferOrder transfer);

    Task<object> ListCustomers(CancellationToken cancellationToken = default);
    Task<Customer?> FindCustomer(Guid id, CancellationToken cancellationToken = default);
    void AddCustomer(Customer customer);

    Task<object> ListOrders(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<SalesOrder?> FindOrder(Guid id, CancellationToken cancellationToken = default);
    Task<bool> OrderReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddOrder(SalesOrder order);

    Task<object> ListCounts(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<CycleCount?> FindCount(Guid id, CancellationToken cancellationToken = default);
    Task<bool> CountReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddCount(CycleCount count);

    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    Task<Balance?> FindBalance(Guid siteId, Guid productId, CancellationToken cancellationToken = default);
    Task Save(CancellationToken cancellationToken = default);
}
