namespace Inventory.Api.Dtos;

/// <summary>Positive unit quantity and a stable idempotency reference.</summary>
public sealed record StockWrite(Guid ProductId, Guid SiteId, int Quantity, Guid Reference);
