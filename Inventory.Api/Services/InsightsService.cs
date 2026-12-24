using System.Globalization;
using System.Text;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class InsightsService(
    IInsightsRepository repository,
    Scope scope) : IInsightsService
{
    internal static string EscapeCsv(string value)
    {
        var sanitized = value.Replace("\"", "\"\"");
        return $"\"{sanitized}\"";
    }

    public Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        repository.GetDashboardAsync(scope.Warehouse, cancellationToken);

    public Task<object> ListAuditAsync(string? entity, CancellationToken cancellationToken = default) =>
        repository.ListAuditAsync(entity, cancellationToken);

    public Task<List<ValuationReportRow>> GetValuationReportAsync(
        CancellationToken cancellationToken = default) =>
        repository.GetValuationReportAsync(scope.Warehouse, cancellationToken);

    public async Task<string> ExportValuationCsvAsync(CancellationToken cancellationToken = default)
    {
        var rows = await repository.GetValuationReportAsync(scope.Warehouse, cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("WarehouseId,ProductId,Sku,ProductName,OnHand,UnitPrice,Valuation");
        foreach (var row in rows)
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
