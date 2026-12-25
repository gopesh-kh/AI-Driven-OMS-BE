namespace Inventory.Api.Dtos;

/// <summary>Public User projection for authorized queries.</summary>
public sealed record UserView(
    string Id,
    string? UserName,
    string? Email,
    string Role,
    Guid? WarehouseId,
    bool Disabled);

/// <summary>Public Site projection for authorized queries.</summary>
public sealed record SiteView(
    Guid Id,
    string Name,
    string Kind,
    Guid? ParentId,
    Guid WarehouseId);

/// <summary>Public Balance projection for authorized queries.</summary>
public sealed record BalanceView(
    Guid WarehouseId,
    Guid SiteId,
    Guid ProductId,
    long OnHand,
    long Reserved,
    long Available);

/// <summary>Public Ledger projection for authorized queries.</summary>
public sealed record LedgerView(
    Guid ProductId,
    Guid WarehouseId,
    Guid SiteId,
    int Delta,
    int Held,
    string Reason,
    Guid Reference,
    DateTimeOffset CreatedAt,
    string CreatedBy);

/// <summary>Public Product projection for authorized queries.</summary>
public sealed record ProductView(
    Guid Id,
    string Sku,
    string Name,
    string Category,
    string Unit,
    decimal Price);

/// <summary>Public Transfer projection for authorized queries.</summary>
public sealed record TransferView(
    Guid Id,
    Guid ProductId,
    Guid SourceSiteId,
    Guid DestinationSiteId,
    int RequestedQuantity,
    int DispatchedQuantity,
    int ReceivedQuantity,
    int DiscrepancyQuantity,
    DateTimeOffset RequestedAt,
    DateTimeOffset LastTransitionAt,
    string Status,
    Guid RequestReference);

/// <summary>Public SalesOrder projection for authorized queries.</summary>
public sealed record SalesOrderView(
    Guid Id,
    Guid CustomerId,
    Guid SiteId,
    Guid ProductId,
    int OrderedQuantity,
    int ReservedQuantity,
    int ShippedQuantity,
    int ReturnedQuantity,
    decimal UnitPrice,
    decimal TotalAmount,
    string Status,
    Guid RequestReference);

/// <summary>Public CycleCount projection for authorized queries.</summary>
public sealed record CycleCountView(
    Guid Id,
    Guid SiteId,
    Guid ProductId,
    int SnapshotQuantity,
    int CountedQuantity,
    int VarianceQuantity,
    string Reason,
    string Status,
    Guid RequestReference);

/// <summary>Public Customer projection for authorized queries.</summary>
public sealed record CustomerView(
    Guid Id,
    string? Name,
    string? Email,
    decimal CreditLimit,
    bool Active);

/// <summary>Public PurchaseOrder projection for authorized queries.</summary>
public sealed record PurchaseOrderView(
    Guid Id,
    Guid SupplierId,
    Guid WarehouseId,
    Guid SiteId,
    Guid ProductId,
    int OrderedQuantity,
    int ReceivedQuantity,
    int ReturnedQuantity,
    int NetReceived,
    decimal UnitPrice,
    decimal TotalAmount,
    string Status,
    Guid RequestReference,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? SentAt);

/// <summary>Public SupplierPrice projection for authorized queries.</summary>
public sealed record SupplierPriceView(
    Guid Id,
    Guid SupplierId,
    Guid ProductId,
    decimal UnitPrice,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

/// <summary>Public Supplier projection for authorized queries.</summary>
public sealed record SupplierView(
    Guid Id,
    string Name,
    string? ContactName,
    string? ContactEmail,
    int LeadTimeDays,
    bool Active);

/// <summary>Public Rule projection for authorized queries.</summary>
public sealed record RuleView(
    Guid Id,
    string Kind,
    int RuleVersion,
    decimal Threshold,
    string Unit,
    string Description,
    bool Active,
    DateTimeOffset CreatedAt,
    string CreatedBy);

/// <summary>Public Approval projection for authorized queries.</summary>
public sealed record ApprovalView(
    Guid Id,
    string RuleKind,
    int RuleVersion,
    Guid ReferenceId,
    Guid? WarehouseId,
    decimal Value,
    decimal Threshold,
    string Status,
    string Reason,
    string? DecidedBy,
    DateTimeOffset? DecidedAt,
    DateTimeOffset CreatedAt);

/// <summary>Public Audit projection for authorized queries.</summary>
public sealed record AuditView(
    Guid Id,
    Guid RecordId,
    string Entity,
    string Actor,
    string Action,
    string TraceId,
    DateTimeOffset At);
