namespace Inventory.Api.Dtos;

internal sealed record AiSellerFact(string Sku, string Product, long Shipped);
internal sealed record AiStockFact(string Sku, string Product, string Warehouse, long OnHand,
    long Reserved, int Reorder, long Shipped, long Incoming);
internal sealed record AiDeliveryFact(string Supplier, string Sku, string Warehouse, int Ordered,
    int Received, DateTimeOffset SentAt, int LeadTimeDays);
