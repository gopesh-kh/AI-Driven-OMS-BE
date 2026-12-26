using System.Globalization;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed partial class AiService(
    IInsightsRepository insightsRepository,
    IAdministrationRepository administrationRepository,
    NarrativeService narratives,
    TimeProvider clock,
    ILogger<AiService> logger,
    Scope scope) : IAiService
{
    [LoggerMessage(1101, LogLevel.Information, "Assistant intent {Intent} answered by {Source}")]
    private static partial void Answered(ILogger logger, string intent, string source);

    internal const string LocalFallbackSource = "local-rule-engine";

    [System.Text.RegularExpressions.GeneratedRegex(
        @"\b(delete|update|create|drop|remove|approve|reject|cancel|modify|insert|truncate|overwrite|adjust|reserve|dispatch)\b")]
    private static partial System.Text.RegularExpressions.Regex WriteCommand();

    internal static string DetectIntent(string question)
    {
        var normalized = question.Trim().ToLowerInvariant();
        if (WriteCommand().IsMatch(normalized))
        {
            return "mutation-rejected";
        }
        if (normalized.Contains("forecast") || normalized.Contains("demand")) return "demand-forecast";
        if (normalized.Contains("seller")) return "top-sellers";
        if (normalized.Contains("approval") || normalized.Contains("pending") || normalized.Contains("alert"))
        {
            return "pending-approvals";
        }
        if (normalized.Contains("low") || normalized.Contains("shortage") || normalized.Contains("stock") || normalized.Contains("valuation"))
        {
            return "stock-valuation";
        }
        if (normalized.Contains("trend"))
        {
            return "demand-forecast";
        }
        if (normalized.Contains("purchase") || normalized.Contains("order") || normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("po"))
        {
            return "open-orders";
        }
        return "overview";
    }

    public async Task<AiAskResponse> AskAsync(
        AiAskRequest request,
        CancellationToken cancellationToken = default)
    {
        var intent = DetectIntent(request.Question);
        if (intent == "mutation-rejected")
        {
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                "The AI assistant is read-only. Please use the workspace forms to create, approve, or modify records.",
                []);
        }

        if (request.WarehouseId is Guid requested) scope.Demand(requested);
        var warehouse = request.WarehouseId ?? scope.Warehouse;
        var response = await AnswerAsync(intent, warehouse, request, cancellationToken);
        var result = await narratives.ExplainAsync(response, cancellationToken);
        Answered(logger, intent, result.Source);
        return result;
    }

    private async Task<AiAskResponse> AnswerAsync(string intent, Guid? warehouse, AiAskRequest request, CancellationToken cancellationToken)
    {
        if (intent == "top-sellers" || (intent == "stock-valuation" &&
            (request.Question.Contains("low", StringComparison.OrdinalIgnoreCase) ||
             request.Question.Contains("shortage", StringComparison.OrdinalIgnoreCase))))
        {
            var rows = await insightsRepository.Activity(warehouse, clock.GetUtcNow(), 90, cancellationToken);
            if (intent == "top-sellers")
                return new(intent, LocalFallbackSource, "Top ten sellers by units shipped over 90 days.",
                    rows.GroupBy(row => row.Sku).Select(group => (group.Key, Units: group.Sum(row => row.Shipped)))
                        .Where(row => row.Units > 0).OrderByDescending(row => row.Units).Take(10)
                        .Select(row => new AiInsightItem(row.Key, $"{row.Units}", "Units shipped")).ToList());
            var sites = await administrationRepository.ListSites(warehouse, cancellationToken);
            var siteNames = sites.ToDictionary(site => site.Id, site => site.Name);
            return new(intent, LocalFallbackSource, "Available stock at or below a configured reorder point.",
                rows.Where(row => row.Available <= row.Reorder)
                    .Select(row =>
                    {
                        var warehouseName = siteNames.TryGetValue(row.WarehouseId, out var name)
                            ? name
                            : "Warehouse";
                        return new AiInsightItem($"{row.Sku} · {warehouseName}", $"{row.Available}", $"Reorder at {row.Reorder}");
                    }).ToList());
        }
        if (intent == "demand-forecast")
        {
            var history = await insightsRepository.Demand(warehouse, clock.GetUtcNow(), cancellationToken);
            return new AiAskResponse(intent, LocalFallbackSource,
                history.Count == 0 ? "Insufficient shipment history for a demand estimate." :
                     $"Up to five SKUs by shipped volume. Next {request.HorizonDays} days based on shipments, recent trend and prior-year demand when available.",
                history.Select(row =>
                {
                    var error = DemandForecast.AbsoluteError(row);
                    return new AiInsightItem(row.Sku,
                        $"{DemandForecast.Units(row, request.HorizonDays):0.##} units per {(request.HorizonDays == 7 ? "week" : $"{request.HorizonDays} days")}",
                        error.HasValue
                            ? $"Last 28 days: {row.Recent} shipped"
                            : "Limited shipment history. No reliable backtest yet.", error);
                }).ToList());
        }
        var summary = await insightsRepository.GetDashboardAsync(warehouse, cancellationToken);
        var valuationRows = intent == "stock-valuation"
            ? await insightsRepository.GetValuationReportAsync(warehouse, cancellationToken)
            : new List<ValuationReportRow>();
        var culture = CultureInfo.InvariantCulture;

        return intent switch
        {
            "pending-approvals" => new AiAskResponse(
                intent,
                LocalFallbackSource,
                $"There are {summary.PendingApprovals} pending approval requests and {summary.OpenPurchaseOrders} open purchase orders awaiting action.",
                [
                    new AiInsightItem("Pending approvals", summary.PendingApprovals.ToString(culture), "Review in Approval queue"),
                    new AiInsightItem("Open purchase orders", summary.OpenPurchaseOrders.ToString(culture), "Includes Draft, Submitted, Approved, Sent, and PartiallyReceived"),
                    new AiInsightItem("In-transit transfers", summary.InTransitTransfers.ToString(culture), "Transfers currently moving between warehouses")
                ]),
            "stock-valuation" => new AiAskResponse(
                intent,
                LocalFallbackSource,
                $"Across your authorized warehouses, {summary.TotalOnHand} units are on hand ({summary.TotalAvailable} available, {summary.TotalReserved} reserved) with a total estimated valuation of ${valuationRows.Sum(row => row.Valuation):N2}.",
                valuationRows
                    .OrderByDescending(row => row.Valuation)
                    .Take(5)
                    .Select(row => new AiInsightItem(
                        $"{row.ProductName} ({row.Sku})",
                        $"{row.OnHand} units",
                        $"Valuation: ${row.Valuation:N2}"))
                    .ToList()),
            "open-orders" => new AiAskResponse(
                intent,
                LocalFallbackSource,
                $"You currently have {summary.OpenPurchaseOrders} open purchase orders and {summary.OpenSalesOrders} open sales orders across {summary.ActiveSuppliers} active suppliers.",
                [
                    new AiInsightItem("Open purchase orders", summary.OpenPurchaseOrders.ToString(culture), "Manage lifecycle in Purchase orders"),
                    new AiInsightItem("Open sales orders", summary.OpenSalesOrders.ToString(culture), "Tracked for reservation and shipment"),
                    new AiInsightItem("Active suppliers", summary.ActiveSuppliers.ToString(culture), "Available for replenishment")
                ]),
            _ => new AiAskResponse(
                intent,
                LocalFallbackSource,
                $"Inventory overview: {summary.ActiveProducts} active SKUs, {summary.TotalOnHand} units on hand ({summary.TotalAvailable} available), {summary.OpenPurchaseOrders} open purchase orders, and {summary.PendingApprovals} pending approvals.",
                [
                    new AiInsightItem("On-hand units", summary.TotalOnHand.ToString(culture), "Total physical stock"),
                    new AiInsightItem("Available units", summary.TotalAvailable.ToString(culture), "Ready for orders or transfers"),
                    new AiInsightItem("Pending approvals", summary.PendingApprovals.ToString(culture), "Needs administrator decision"),
                    new AiInsightItem("Active SKUs", summary.ActiveProducts.ToString(culture), "Tracked in catalog")
                ])
        };
    }
}
