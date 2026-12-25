namespace Inventory.Api.Persistence;

internal enum PurchaseOrderStatus
{
    Draft,
    Submitted,
    Approved,
    Sent,
    PartiallyReceived,
    Received
}

internal sealed class PurchaseOrder : Record
{
    public Guid? ApprovalRequestId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid SiteId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public int OrderedQuantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public int ReturnedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public Guid RequestReference { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? SentAt { get; set; }
}
