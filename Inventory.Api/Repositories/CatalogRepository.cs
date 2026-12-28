using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

internal sealed class CatalogRepository(
    InventoryContext context,
    IHttpContextAccessor accessor) : ICatalogRepository
{
    public async Task<IEnumerable<ProductView>> ListProducts(
        string? search,
        CancellationToken cancellationToken = default)
    {
        return await context.Products
            .AsNoTracking()
            .Where(product =>
                search == null ||
                product.Name.Contains(search) ||
                product.Sku.Contains(search))
            .OrderBy(product => product.Sku)
            .ThenBy(product => product.Id)
            .Select(product => new ProductView(
                product.Id,
                product.Sku,
                product.Name,
                product.Category,
                product.Unit,
                product.Price))
            .ToPagedListAsync(accessor, cancellationToken);
    }

    public Task<Product?> FindProduct(Guid id, CancellationToken cancellationToken = default) =>
        context.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<Site?> FindSite(Guid id, CancellationToken cancellationToken = default) =>
        context.Sites.AsNoTracking().SingleOrDefaultAsync(site => site.Id == id, cancellationToken);

    public Task<StockLimit?> FindLimit(
        Guid productId,
        Guid warehouseId,
        CancellationToken cancellationToken = default) =>
        context.StockLimits.SingleOrDefaultAsync(
            item => item.ProductId == productId && item.WarehouseId == warehouseId,
            cancellationToken);

    public void AddProduct(Product product) => context.Add(product);

    public void AddLimit(StockLimit limit) => context.Add(limit);

    public Task Save(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(
            cancellationToken == default
                ? accessor.HttpContext!.RequestAborted
                : cancellationToken);
}
