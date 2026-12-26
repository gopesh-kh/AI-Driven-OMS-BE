using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface ISupplierRepository
{
    Task<IEnumerable<SupplierView>> ListSuppliers(string? search, bool includeContacts, CancellationToken cancellationToken = default);
    Task<Supplier?> FindSupplier(Guid id, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    Task<SupplierPriceView?> ResolveEffectivePrice(
        Guid supplierId,
        Guid productId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
    Task<(int Total, int OnTime, int Complete)> GetDeliveryCounts(
        Guid supplierId,
        CancellationToken cancellationToken = default);
    void AddSupplier(Supplier supplier);
    void AddPrice(SupplierPrice price);
    Task Save(CancellationToken cancellationToken = default);
}
