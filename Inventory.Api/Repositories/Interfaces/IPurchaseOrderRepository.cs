using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IPurchaseOrderRepository
{
    Task<IEnumerable<PurchaseOrderView>> ListOrders(Guid? warehouseFilter, CancellationToken cancellationToken = default);
    Task<PurchaseOrder?> FindOrder(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseOrder?> FindByReference(Guid reference, CancellationToken cancellationToken = default);
    Task<Supplier?> FindSupplier(Guid id, CancellationToken cancellationToken = default);
    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    void AddMetric(SupplierDeliveryMetric metric);
    void AddOrder(PurchaseOrder order);
    Task Save(CancellationToken cancellationToken = default);
}
