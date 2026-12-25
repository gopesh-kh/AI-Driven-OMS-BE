using Inventory.Api.Dtos;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IInsightsRepository
{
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
}
