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
    internal const string TransfersRoute = $"{RoutePrefix}/transfers";
    internal const string CustomersRoute = $"{RoutePrefix}/customers";
    internal const string OrdersRoute = $"{RoutePrefix}/orders";
    internal const string CountsRoute = $"{RoutePrefix}/counts";
    internal const string DashboardRoute = $"{RoutePrefix}/dashboard";
    internal const string AuditRoute = $"{RoutePrefix}/audit";
    internal const string ReportsRoute = $"{RoutePrefix}/reports";
    internal const string AiRoute = $"{RoutePrefix}/ai";
}
