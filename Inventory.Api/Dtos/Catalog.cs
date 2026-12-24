namespace Inventory.Api.Dtos;

/// <summary>SKU, classification and unit selling price.</summary>
public sealed record ProductInput(string Sku, string Name, string Category, string Unit, decimal Price);

/// <summary>Ordered stock thresholds for one product and warehouse.</summary>
public sealed record Thresholds(Guid ProductId, Guid WarehouseId, int Safety, int Reorder, int Maximum);
