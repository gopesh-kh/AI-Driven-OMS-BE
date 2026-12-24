using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Persistence;

internal enum RuleKind
{
    StockThreshold,
    CreditLimit,
    BackOrderPolicy,
    PoDuplicationWindowHours,
    PoApprovalAmount,
    ReceiptTolerancePercent,
    TransferSlaHours,
    CountVariancePercent
}

internal enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected
}

internal sealed class RuleDefinition : Record
{
    public RuleKind Kind { get; set; }
    public int RuleVersion { get; set; } = 1;
    public decimal Threshold { get; set; }

    [MaxLength(32)]
    public required string Unit { get; set; }

    [MaxLength(200)]
    public required string Description { get; set; }

    public bool Active { get; set; } = true;
}

internal sealed class ApprovalRequest : Record
{
    public RuleKind RuleKind { get; set; }
    public int RuleVersion { get; set; }
    public Guid ReferenceId { get; set; }
    public Guid? WarehouseId { get; set; }
    public decimal Value { get; set; }
    public decimal Threshold { get; set; }
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;

    [MaxLength(200)]
    public required string Reason { get; set; }

    [MaxLength(128)]
    public string? DecidedBy { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }
}
