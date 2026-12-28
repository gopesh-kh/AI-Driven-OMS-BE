using System.Globalization;
using Inventory.Api.Dtos;

namespace Inventory.Api.Services;

/// <summary>Builds the same factual table for the rule engine, the local model and the UI.</summary>
internal static class AiContextTables
{
    internal static AiAskResponse Sellers(IReadOnlyList<AiSellerFact> rows) =>
        new("top-sellers", AiService.LocalFallbackSource,
            rows.Count > 0 ? "Top ten sellers by units shipped over 90 days." : "No shipments in the last 90 days.",
            rows.Select(row => new AiInsightItem(row.Sku, Number(row.Shipped), "Units shipped")).ToList(),
            new AiDataTable("Top sellers", ["SKU", "Product", "Units shipped"],
                rows.Select(row => (IReadOnlyList<string?>)[row.Sku, row.Product, Number(row.Shipped)]).ToList(),
                "Last 90 days. Sales are combined across the selected warehouse scope."));

    internal static AiAskResponse Stock(IReadOnlyList<AiStockFact> rows) =>
        new("stock-valuation", AiService.LocalFallbackSource,
            rows.Count > 0 ? "Stock and reorder details for this warehouse scope." : "No matching reorder records.",
            [],
            new AiDataTable("Stock and reorder details",
                ["SKU", "Product", "Warehouse", "On hand", "Reserved", "Available", "Reorder level",
                    "Shipped in 30 days", "Incoming units"],
                rows.Select(row => (IReadOnlyList<string?>)[row.Sku, row.Product, row.Warehouse, Number(row.OnHand),
                    Number(row.Reserved), Number(row.OnHand - row.Reserved), Number(row.Reorder),
                    Number(row.Shipped), Number(row.Incoming)]).ToList(),
                "Incoming units are from sent or partly received purchase orders. Up to 15 rows."));

    internal static AiAskResponse Deliveries(IReadOnlyList<AiDeliveryFact> rows) =>
        new("purchase-deliveries", AiService.LocalFallbackSource,
            rows.Count > 0 ? "Purchase deliveries with quantities still due." : "No purchase deliveries are outstanding.",
            [],
            new AiDataTable("Outstanding purchase deliveries",
                ["Supplier", "SKU", "Warehouse", "Ordered", "Received", "Still due", "Estimated arrival"],
                rows.Select(row => (IReadOnlyList<string?>)[row.Supplier, row.Sku, row.Warehouse, Number(row.Ordered),
                    Number(row.Received), Number(row.Ordered - row.Received),
                    row.SentAt.AddDays(row.LeadTimeDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)]).ToList(),
                "Arrival is estimated from the send date and supplier lead time. Up to 15 rows."));

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
}
