using Inventory.Api.Dtos;

namespace Inventory.Api.Repositories.Interfaces;

internal interface IInsightsRepository
{
    Task<DashboardSummary> GetDashboardAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default);
    Task<object> ListAuditAsync(string? entity, CancellationToken cancellationToken = default);
    Task<List<ValuationReportRow>> GetValuationReportAsync(
        Guid? warehouseFilter,
        CancellationToken cancellationToken = default);
}
