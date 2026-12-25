using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Persistence;

internal enum CountStatus
{
    Draft,
    PendingApproval,
    Approved,
    Posted
}

internal sealed class CycleCount : Record
{
    public Guid SiteId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    [MaxLength(8)]
    public byte[]? BalanceVersion { get; set; }
    public int SnapshotQuantity { get; set; }
    public int CountedQuantity { get; set; }
    public int VarianceQuantity { get; set; }

    [MaxLength(200)]
    public required string Reason { get; set; }

    public CountStatus Status { get; set; } = CountStatus.Draft;
    public Guid RequestReference { get; set; }
}
