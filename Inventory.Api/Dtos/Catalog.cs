using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>SKU, classification and unit selling price.</summary>
public sealed record ProductInput(
    [Required, MinLength(1), MaxLength(64)] string Sku,
    [Required, MinLength(1), MaxLength(100)] string Name,
    [Required, MinLength(1), MaxLength(64)] string Category,
    [Required, MinLength(1), MaxLength(32)] string Unit,
    [Range(0, 999999999.99)] decimal Price);

/// <summary>Ordered stock thresholds for one product and warehouse.</summary>
public sealed record Thresholds(
    Guid ProductId,
    Guid WarehouseId,
    [Range(0, int.MaxValue)] int Safety,
    [Range(0, int.MaxValue)] int Reorder,
    [Range(0, int.MaxValue)] int Maximum);
