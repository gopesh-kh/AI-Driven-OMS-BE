using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Persistence;

internal sealed class Supplier : Record
{
    [MaxLength(100)]
    public required string Name { get; set; }

    public string? ProtectedContact { get; set; }

    [MaxLength(100)]
    public required string ContactName { get; set; }

    [MaxLength(256)]
    public required string ContactEmail { get; set; }

    public int LeadTimeDays { get; set; }
    public bool Active { get; set; } = true;
}

internal sealed class SupplierPrice : Record
{
    public Guid SupplierId { get; set; }
    public Guid ProductId { get; set; }
    public decimal UnitPrice { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}

internal sealed class SupplierDeliveryMetric : Record
{
    public Guid SupplierId { get; set; }
    public bool OnTime { get; set; }
    public bool CompleteQuantity { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
