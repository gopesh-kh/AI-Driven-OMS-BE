namespace Inventory.Api.Dtos;

/// <summary>Allowlisted business entities readable through natural-language queries.</summary>
internal enum AiQueryEntity
{
    Products,
    Balances,
    PurchaseOrders,
    SalesOrders,
    Transfers,
    CycleCounts,
    Suppliers,
    Customers
}

/// <summary>Validated, parameterized read-only query plan produced from natural language.</summary>
internal sealed record AiQueryPlan(
    AiQueryEntity Entity,
    string? Status = null,
    string? SortBy = null,
    bool Descending = false,
    int Limit = 15);
