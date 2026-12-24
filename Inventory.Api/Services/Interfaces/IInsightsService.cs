using Inventory.Api.Dtos;

namespace Inventory.Api.Services.Interfaces;

/// <summary>Scoped dashboard aggregates, append-only audit history and reporting workflows.</summary>
public interface IInsightsService
{
    /// <summary>Compute scoped dashboard summary metrics.</summary>
    Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default);

    /// <summary>List append-only non-sensitive audit history entries.</summary>
    Task<object> ListAuditAsync(string? entity, CancellationToken cancellationToken = default);

    /// <summary>Get scoped inventory valuation report rows.</summary>
    Task<List<ValuationReportRow>> GetValuationReportAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Build a scoped inventory valuation CSV export.</summary>
    Task<string> ExportValuationCsvAsync(CancellationToken cancellationToken = default);
}
