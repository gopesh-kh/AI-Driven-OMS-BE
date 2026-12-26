using System.ComponentModel.DataAnnotations;
namespace Inventory.Api.Persistence;

internal sealed class Balance : Record
{
    public Guid ProductId { get; set; }
    public Guid SiteId { get; set; }
    public Guid WarehouseId { get; set; }
    public int OnHand { get; set; }
    public int Reserved { get; set; }
    public int Available => OnHand - Reserved;
}
internal sealed class Movement : Record
{
    public Guid ProductId { get; set; }
    public Guid SiteId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid Reference { get; set; }
    public required string Reason { get; set; }
    public int Delta { get; set; }
    public int Held { get; set; }
}
