using Inventory.Api.Dtos;
using Inventory.Api.Persistence;

namespace Inventory.Api.Repositories.Interfaces;

internal interface ICatalogRepository
{
    Task<IEnumerable<ProductView>> ListProducts(string? search, CancellationToken cancellationToken = default);
    Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default);
    Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default);
    Task<StockLimit?> FindLimit(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
    void AddProduct(Product product);
    void AddLimit(StockLimit limit);
    Task Save(CancellationToken cancellationToken = default);
}
