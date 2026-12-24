using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Positive unit quantity and a stable idempotency reference.</summary>
public sealed record StockWrite(
    Guid ProductId,
    Guid SiteId,
    [Range(1, int.MaxValue)] int Quantity,
    Guid Reference);
