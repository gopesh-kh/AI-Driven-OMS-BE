using System.ComponentModel.DataAnnotations;
namespace Inventory.Api.Persistence;

internal sealed class Product : Record
{
    [MaxLength(100)] public required string Sku { get; set; }
    public required string Name { get; set; }
    public required string Category { get; set; }
    public required string Unit { get; set; }
    public decimal Price { get; set; }
}
internal sealed class StockLimit : Record
{
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public int Safety { get; set; }
    public int Reorder { get; set; }
    public int Maximum { get; set; }
}
