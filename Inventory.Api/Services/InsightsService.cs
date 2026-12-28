using System.Globalization;
using System.Text;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class InsightsService(
    IInsightsRepository repository,
    TimeProvider clock,
    Scope scope) : IInsightsService
{
    private Guid? ResolveWarehouse(Guid? warehouseId)
    {
        if (warehouseId is Guid requested) scope.Demand(requested);
        return warehouseId ?? scope.Warehouse;
    }

    public Task<List<ActivityRow>> Activity(Guid? warehouseId, int days, CancellationToken token) =>
        repository.Activity(ResolveWarehouse(warehouseId), clock.GetUtcNow(), days, token);

    public Task<List<SupplierActivity>> SupplierActivity(Guid? warehouseId, int days, CancellationToken token) =>
        repository.SupplierActivity(ResolveWarehouse(warehouseId), clock.GetUtcNow().AddDays(-days), token);

    internal static string EscapeCsv(string value)
    {
        // Spreadsheet clients can evaluate quoted cells after trimming leading whitespace.
        var trimmed = value.AsSpan().TrimStart();
        if ((!trimmed.IsEmpty && "=+-@".Contains(trimmed[0])) || value.StartsWith('\t') ||
            value.StartsWith('\r') || value.StartsWith('\n'))
        {
            value = "'" + value;
        }

        var sanitized = value.Replace("\"", "\"\"");
        return $"\"{sanitized}\"";
    }

    public Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        repository.GetDashboardAsync(scope.Warehouse, cancellationToken);

    public Task<IEnumerable<AuditView>> ListAuditAsync(string? entity, Guid? recordId, string? action, CancellationToken cancellationToken = default) =>
        repository.ListAuditAsync(entity, recordId, action, cancellationToken);

    public Task<List<ValuationReportRow>> GetValuationReportAsync(
        Guid? warehouseId,        CancellationToken cancellationToken = default) =>
        repository.GetValuationReportAsync(ResolveWarehouse(warehouseId), cancellationToken);

    public async Task<string> ExportValuationCsvAsync(Guid? warehouseId, CancellationToken cancellationToken = default)
    {
        var rows = await repository.GetValuationReportAsync(ResolveWarehouse(warehouseId), cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("WarehouseId,ProductId,Sku,ProductName,OnHand,UnitPrice,Valuation");
        foreach(var row in rows)
        {
            builder.Append(row.WarehouseId).Append(',')
                .Append(row.ProductId).Append(',')
                .Append(EscapeCsv(row.Sku)).Append(',')
                .Append(EscapeCsv(row.ProductName)).Append(',')
                .Append(row.OnHand).Append(',')
                .Append(row.UnitPrice.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                .AppendLine(row.Valuation.ToString("F2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
}
