using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Creates a transfer request between two different warehouse locations.</summary>
public sealed record TransferInput(
    Guid ProductId,
    Guid SourceSiteId,
    Guid DestinationSiteId,
    [Range(1, int.MaxValue)] int Quantity,
    Guid Reference);

/// <summary>Records actual units received at destination, tracking any discrepancy.</summary>
public sealed record ReceiveTransferInput(
    [Range(0, int.MaxValue)] int Quantity,
    Guid Reference);

/// <summary>Creates a customer record with a credit limit.</summary>
public sealed record CustomerInput(
    [Required, MinLength(1), MaxLength(100)] string Name,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Range(0, 999999999.99)] decimal CreditLimit);

/// <summary>Creates a sales order against a customer and warehouse location.</summary>
public sealed record SalesOrderInput(
    Guid CustomerId,
    Guid SiteId,
    Guid ProductId,
    [Range(1, int.MaxValue)] int Quantity,
    [Range(0, 999999999.99)] decimal UnitPrice,
    Guid Reference,
    bool AllowBackorder = true);

/// <summary>Records a physical cycle count and variance reason.</summary>
public sealed record CycleCountInput(
    Guid SiteId,
    Guid ProductId,
    [Range(0, int.MaxValue)] int CountedQuantity,
    [Required, MinLength(1), MaxLength(200)] string Reason,
    Guid Reference);

/// <summary>Scoped dashboard aggregate summary.</summary>
public sealed record DashboardSummary(
    long TotalOnHand,
    long TotalReserved,
    long TotalAvailable,
    int ActiveProducts,
    int ActiveSuppliers,
    int PendingApprovals,
    int OpenPurchaseOrders,
    int InTransitTransfers,
    int OpenSalesOrders,
    decimal StockValue,
    long ShippedLast30Days,
    long ShippedPrior30Days,
    int Shortages);

/// <summary>Valuation report row per product and warehouse.</summary>
public sealed record ValuationReportRow(
    Guid WarehouseId,
    Guid ProductId,
    string Sku,
    string ProductName,
    int OnHand,
    decimal UnitPrice,
    decimal Valuation);
