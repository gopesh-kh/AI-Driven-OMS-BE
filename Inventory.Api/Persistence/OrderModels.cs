using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Persistence;

internal enum SalesOrderStatus
{
    Pending,
    Reserved,
    BackOrdered,
    Shipped,
    Cancelled,
    Picked,
    Packed
}

internal sealed class Customer : Record
{
    public string? ProtectedContact { get; set; }

    [MaxLength(100)]
    public required string Name { get; set; }

    [MaxLength(256)]
    public required string Email { get; set; }

    public decimal CreditLimit { get; set; }
    public bool Active { get; set; } = true;
}

internal sealed class SalesOrder : Record
{
    public Guid CustomerId { get; set; }
    public Guid SiteId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public int OrderedQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int ReturnedQuantity { get; set; }
    public int ShippedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Pending;
    public Guid RequestReference { get; set; }
}
