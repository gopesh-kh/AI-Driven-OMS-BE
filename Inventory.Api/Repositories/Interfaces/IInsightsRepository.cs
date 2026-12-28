using Inventory.Api.Dtos;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IInsightsRepository
{
    Task<List<AiSellerFact>> TopSellers(Guid? warehouse, DateTimeOffset now, CancellationToken token);
    Task<List<AiStockFact>> ReorderStock(Guid? warehouse, DateTimeOffset now, string question, CancellationToken token);
    Task<List<AiDeliveryFact>> OutstandingDeliveries(Guid? warehouse, CancellationToken token);
    Task<List<ActivityRow>> Activity(Guid? warehouse, DateTimeOffset now, int days, CancellationToken token);
    Task<List<SupplierActivity>> SupplierActivity(Guid? warehouse, DateTimeOffset start, CancellationToken token);
    Task<List<DemandHistory>> Demand(Guid? warehouse, DateTimeOffset now, CancellationToken cancellationToken);
    Task<DashboardSummary> GetDashboardAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditView>> ListAuditAsync(string? entity, Guid? recordId, string? action, CancellationToken cancellationToken = default);
    Task<List<ValuationReportRow>> GetValuationReportAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default);
    Task<AiDataTable> RunQueryPlanAsync(
        AiQueryPlan plan,
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default);
}
