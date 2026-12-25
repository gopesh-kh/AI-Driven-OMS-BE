using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Scoped dashboard aggregates, append-only audit history and reporting workflows.</summary>
public interface IInsightsService
{
    /// <summary>Movement, last receipt age, turnover and shipped units.</summary>
    Task<List<ActivityRow>> Activity(Guid? warehouseId, int days, CancellationToken token);

    /// <summary>Supplier fulfillment for orders sent during the reporting period.</summary>
    Task<List<SupplierActivity>> SupplierActivity(Guid? warehouseId, int days, CancellationToken token);

    /// <summary>Compute scoped dashboard summary metrics.</summary>
    Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default);

    /// <summary>List append-only non-sensitive audit history entries.</summary>
    Task<IEnumerable<AuditView>> ListAuditAsync(string? entity, Guid? recordId, string? action, CancellationToken cancellationToken = default);

    /// <summary>Get scoped inventory valuation report rows.</summary>
    Task<List<ValuationReportRow>> GetValuationReportAsync(
        Guid? warehouseId,        CancellationToken cancellationToken = default);

    /// <summary>Build a scoped inventory valuation CSV export.</summary>
    Task<string> ExportValuationCsvAsync(Guid? warehouseId, CancellationToken cancellationToken = default);
}
