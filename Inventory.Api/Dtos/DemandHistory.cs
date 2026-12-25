namespace Inventory.Api.Dtos;

/// <summary>Shipment totals in consecutive four-week periods and the matching period one year earlier.</summary>
public sealed record DemandHistory(string Sku, long Recent, long Previous, long Older, long YearAgo, long PriorSeason, long BeforePriorSeason = 0);

/// <summary>Warehouse movement and sales aggregates for a rolling reporting period.</summary>
public sealed record ActivityRow(Guid WarehouseId, string Sku, long Opening, long Closing, long Received,
    long Outbound, long Shipped, int? DaysSinceReceipt, decimal? Turnover, long Available, int? Reorder);

/// <summary>Order fulfillment for one supplier in the authorized period.</summary>
public sealed record SupplierActivity(string Supplier, long Ordered, long Received, long Returned);
