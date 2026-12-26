using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IOperationsRepository
{
    Task<IEnumerable<TransferView>> ListTransfers(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<TransferOrder?> FindTransfer(Guid id, CancellationToken cancellationToken = default);
    Task<bool> TransferReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddTransfer(TransferOrder transfer);

    Task<IEnumerable<CustomerView>> ListCustomers(bool includeContacts, CancellationToken cancellationToken = default);
    Task<Customer?> FindCustomer(Guid id, CancellationToken cancellationToken = default);
    void AddCustomer(Customer customer);

    Task<IEnumerable<SalesOrderView>> ListOrders(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<SalesOrder?> FindOrder(Guid id, CancellationToken cancellationToken = default);
    Task<bool> OrderReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddOrder(SalesOrder order);

    Task<IEnumerable<CycleCountView>> ListCounts(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<CycleCount?> FindCount(Guid id, CancellationToken cancellationToken = default);
    Task<bool> CountReferenceExists(Guid reference, CancellationToken cancellationToken = default);
    void AddCount(CycleCount count);

    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    Task<Balance?> FindBalance(Guid siteId, Guid productId, CancellationToken cancellationToken = default);
    Task Save(CancellationToken cancellationToken = default);
}
