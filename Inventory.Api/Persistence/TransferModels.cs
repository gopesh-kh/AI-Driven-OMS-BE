namespace Inventory.Api.Persistence;

internal enum TransferStatus
{
    Requested,
    Approved,
    InTransit,
    Received,
    Discrepancy,
    Cancelled
}

internal sealed class TransferOrder : Record
{
    public Guid ProductId { get; set; }
    public Guid SourceSiteId { get; set; }
    public Guid SourceWarehouseId { get; set; }
    public Guid DestinationSiteId { get; set; }
    public Guid DestinationWarehouseId { get; set; }
    public int RequestedQuantity { get; set; }
    public int DispatchedQuantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public int DiscrepancyQuantity { get; set; }
    public TransferStatus Status { get; set; } = TransferStatus.Requested;
    public Guid RequestReference { get; set; }
}
