using System.Globalization;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed class AiService(
    IInsightsRepository insightsRepository,
    Scope scope) : IAiService
{
    internal const string LocalFallbackSource = "local-rule-engine";

    internal static string DetectIntent(string question)
    {
        var normalized = question.Trim().ToLowerInvariant();
        if (normalized.Contains("delete") || normalized.Contains("update") || normalized.Contains("create") || normalized.Contains("drop"))
        {
            return "mutation-rejected";
        }
        if (normalized.Contains("approval") || normalized.Contains("pending") || normalized.Contains("alert"))
        {
            return "pending-approvals";
        }
        if (normalized.Contains("low") || normalized.Contains("shortage") || normalized.Contains("stock") || normalized.Contains("valuation"))
        {
            return "stock-valuation";
        }
        if (normalized.Contains("forecast") || normalized.Contains("demand") || normalized.Contains("trend"))
        {
            return "demand-forecast";
        }
        if (normalized.Contains("purchase") || normalized.Contains("order") || normalized.Contains("po"))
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

        var summary = await insightsRepository.GetDashboardAsync(scope.Warehouse, cancellationToken);
        var valuationRows = await insightsRepository.GetValuationReportAsync(scope.Warehouse, cancellationToken);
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
            "demand-forecast" => new AiAskResponse(
                intent,
                LocalFallbackSource,
                "Local rule-based forecast: prioritize replenishment for SKUs with the lowest available units relative to active purchase orders. Live Gemini/OpenAI providers remain disabled until free-tier keys are configured.",
                valuationRows
                    .OrderBy(row => row.OnHand)
                    .Take(5)
                    .Select(row => new AiInsightItem(
                        $"{row.ProductName} ({row.Sku})",
                        $"{row.OnHand} on hand",
                        row.OnHand <= 10 ? "Reorder recommended" : "Stock looks healthy"))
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
