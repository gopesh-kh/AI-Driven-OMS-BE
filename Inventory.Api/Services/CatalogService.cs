using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Persistence;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class CatalogService(ICatalogRepository repository) : ICatalogService
{
    internal static string Normalize(string sku) => Lookup.Name(sku).ToUpperInvariant();

    internal static void Validate(int safety, int reorder, int maximum)
    {
        if (safety < 0 || safety > reorder || reorder > maximum)
        {
            throw new WorkflowError("Require 0 ≤ safety ≤ reorder ≤ maximum.");
        }
    }

    public Task<IEnumerable<ProductView>> List(string? search) => repository.ListProducts(search);

    public async Task<Guid> Save(ProductInput input, Guid? id)
    {
        var sku = Normalize(input.Sku);
        if (input.Price < 0 || decimal.Round(input.Price, 2) != input.Price)
        {
            throw new WorkflowError("Invalid price.");
        }

        var product = id.HasValue
            ? await repository.FindProduct(id.Value) ?? throw new WorkflowError("Record unavailable.", 404)
            : new Product
            {
                Sku = sku,
                Name = string.Empty,
                Category = string.Empty,
                Unit = string.Empty
            };

        if (product.Sku != sku)
        {
            throw new WorkflowError("Keep the original SKU.");
        }

        product.Name = Lookup.Name(input.Name);
        product.Category = Lookup.Name(input.Category);
        product.Unit = Lookup.Name(input.Unit);
        product.Price = input.Price;

        if (!id.HasValue)
        {
            repository.AddProduct(product);
        }

        await repository.Save();
        return product.Id;
    }

    public async Task Limits(Thresholds input)
    {
        Validate(input.Safety, input.Reorder, input.Maximum);
        _ = await repository.FindProduct(input.ProductId)
            ?? throw new WorkflowError("Record unavailable.", 404);
        var site = await repository.FindSite(input.WarehouseId)
            ?? throw new WorkflowError("Record unavailable.", 404);
        if (site.ParentId != null)
        {
            throw new WorkflowError("Select a warehouse.");
        }

        var limit = await repository.FindLimit(input.ProductId, input.WarehouseId);
        if (limit is null)
        {
            limit = new StockLimit
            {
                ProductId = input.ProductId,
                WarehouseId = input.WarehouseId
            };
            repository.AddLimit(limit);
        }

        limit.Safety = input.Safety;
        limit.Reorder = input.Reorder;
        limit.Maximum = input.Maximum;
        await repository.Save();
    }
}
