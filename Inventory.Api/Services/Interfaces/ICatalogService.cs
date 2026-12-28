using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Authorized product catalog and stock threshold workflows.</summary>
public interface ICatalogService
{
    /// <summary>Search products by name or SKU.</summary>
    Task<IEnumerable<ProductView>> List(string? search);

    /// <summary>Create or update a product record.</summary>
    Task<Guid> Save(ProductInput input, Guid? id);

    /// <summary>Configure safety, reorder and maximum thresholds for a warehouse.</summary>
    Task Limits(Thresholds input);
}
