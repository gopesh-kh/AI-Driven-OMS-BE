using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Creates a draft purchase order with a unique idempotency reference.</summary>
public sealed record PurchaseOrderInput(
    Guid SupplierId,
    Guid SiteId,
    Guid ProductId,
    [Range(1, int.MaxValue)] int Quantity,
    [Range(0, 999999999.99)] decimal UnitPrice,
    Guid Reference);

/// <summary>Posts a partial or full receipt against a sent purchase order.</summary>
public sealed record ReceivePurchaseOrderInput(
    [Range(1, int.MaxValue)] int Quantity,
    Guid Reference);

/// <summary>Posts a supplier return against previously received units.</summary>
public sealed record ReturnPurchaseOrderInput(
    [Range(1, int.MaxValue)] int Quantity,
    Guid Reference);
