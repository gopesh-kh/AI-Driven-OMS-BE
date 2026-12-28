using System.Text.RegularExpressions;
using Inventory.Api.Dtos;

namespace Inventory.Api.Helpers;

/// <summary>Converts natural-language questions into strict, allowlisted read-only query plans.</summary>
internal static partial class AiQueryPlanParser
{
    internal const int MaxLimit = 25;
    internal const int DefaultLimit = 15;

    [GeneratedRegex(@"\b(aspnet\w*|identityhistory|password|passwordhash|otp|resetotp\w*|secret|token|apikey|email|contact|credentials|sql|pragma|sysobjects|information_schema|union|select\s+\*|exec|execute|xp_|drop|truncate|alter|insert|delete|update)\b", RegexOptions.IgnoreCase)]
    private static partial Regex BlockedTerm();

    [GeneratedRegex(@"\b(?:top|first|last|limit)\s+(\d{1,3})\b", RegexOptions.IgnoreCase)]
    private static partial Regex LimitPattern();

    [GeneratedRegex(@"\b(highest|most|largest|top|expensive|biggest|max|slowest|longest)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DescendingPattern();

    [GeneratedRegex(@"\b(lowest|cheapest|smallest|least|min|fastest|shortest)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AscendingPattern();

    internal static bool IsBlocked(string question) =>
        !string.IsNullOrWhiteSpace(question) && BlockedTerm().IsMatch(question);

    internal static AiQueryPlan? TryParse(string question)
    {
        if (string.IsNullOrWhiteSpace(question) || IsBlocked(question))
            return null;

        var normalized = question.Trim().ToLowerInvariant();
        var limit = ParseLimit(normalized);
        var descending = DescendingPattern().IsMatch(normalized);
        var ascending = AscendingPattern().IsMatch(normalized);
        var isDesc = descending || !ascending;

        if (normalized.Contains("transfer"))
        {
            return new AiQueryPlan(
                AiQueryEntity.Transfers,
                Status: MatchStatus(normalized, ["requested", "approved", "intransit", "in transit", "in-transit", "received", "cancelled"]),
                SortBy: "quantity",
                Descending: isDesc,
                Limit: limit);
        }

        if (normalized.Contains("cycle count") || normalized.Contains("stock count") || normalized.Contains("counts"))
        {
            return new AiQueryPlan(
                AiQueryEntity.CycleCounts,
                Status: MatchStatus(normalized, ["pendingapproval", "pending", "approved", "rejected"]),
                SortBy: "variance",
                Descending: isDesc,
                Limit: limit);
        }

        if (normalized.Contains("purchase order") || normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("po") ||
            normalized.Contains("pos"))
        {
            var status = MatchStatus(normalized, ["draft", "submitted", "approved", "sent", "partiallyreceived", "partially received", "received", "cancelled"]);
            var sort = normalized.Contains("amount") || normalized.Contains("value") || normalized.Contains("expensive") || normalized.Contains("total")
                ? "total"
                : "quantity";
            return new AiQueryPlan(AiQueryEntity.PurchaseOrders, status, sort, isDesc, limit);
        }

        if (normalized.Contains("sales order") || normalized.Contains("sale order") ||
            normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("so"))
        {
            var status = MatchStatus(normalized, ["reserved", "shipped", "backordered", "cancelled", "returned"]);
            var sort = normalized.Contains("amount") || normalized.Contains("value") || normalized.Contains("total")
                ? "total"
                : "quantity";
            return new AiQueryPlan(AiQueryEntity.SalesOrders, status, sort, isDesc, limit);
        }

        if (normalized.Contains("product") || normalized.Contains("sku") || normalized.Contains("catalog"))
        {
            var sort = normalized.Contains("price") || normalized.Contains("expensive") || normalized.Contains("cheap")
                ? "price"
                : "name";
            return new AiQueryPlan(AiQueryEntity.Products, null, sort, sort == "price" && isDesc, limit);
        }

        if (normalized.Contains("customer") && (normalized.Contains("credit") || normalized.Contains("highest") || normalized.Contains("lowest") || normalized.Contains("top")))
        {
            return new AiQueryPlan(AiQueryEntity.Customers, null, "credit", isDesc, limit);
        }

        if (normalized.Contains("supplier") && (normalized.Contains("lead") || normalized.Contains("fastest") || normalized.Contains("slowest")))
        {
            var fastest = normalized.Contains("fastest") || normalized.Contains("shortest") || ascending;
            return new AiQueryPlan(AiQueryEntity.Suppliers, null, "leadtime", !fastest, limit);
        }

        if (normalized.Contains("balance") || (normalized.Contains("stock") && (descending || ascending)))
        {
            return new AiQueryPlan(AiQueryEntity.Balances, null, "available", isDesc, limit);
        }

        return null;
    }

    private static int ParseLimit(string normalized)
    {
        var match = LimitPattern().Match(normalized);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var parsed))
            return Math.Clamp(parsed, 1, MaxLimit);
        return DefaultLimit;
    }

    private static string? MatchStatus(string normalized, string[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (normalized.Contains(candidate))
            {
                return candidate switch
                {
                    "in transit" or "in-transit" => "InTransit",
                    "partially received" => "PartiallyReceived",
                    "pending" => "PendingApproval",
                    _ => char.ToUpperInvariant(candidate[0]) + candidate[1..]
                };
            }
        }
        return null;
    }
}
