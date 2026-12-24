namespace Inventory.Api.Constants;

internal static class ApiConstants
{
    internal const string Version = "v1";
    internal const string RoutePrefix = $"api/{Version}";
    internal const string HealthRoute = $"{RoutePrefix}/health";
    internal const string AuthRoute = $"{RoutePrefix}/auth";
    internal const string AdministrationRoute = $"{RoutePrefix}/administration";
    internal const string CatalogRoute = $"{RoutePrefix}/catalog";
    internal const string InventoryRoute = $"{RoutePrefix}/inventory";
    internal const string RulesRoute = $"{RoutePrefix}/rules";
    internal const string SuppliersRoute = $"{RoutePrefix}/suppliers";
    internal const string PurchaseOrdersRoute = $"{RoutePrefix}/purchase-orders";
}
