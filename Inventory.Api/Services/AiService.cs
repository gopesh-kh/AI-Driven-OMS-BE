using System.Globalization;
using System.Text.RegularExpressions;
using Inventory.Api.Dtos;
using Inventory.Api.Helpers;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services.Interfaces;

namespace Inventory.Api.Services;

internal sealed partial class AiService(
    IInsightsRepository insightsRepository,
    IAdministrationRepository administrationRepository,
    ISupplierRepository supplierRepository,
    IOperationsRepository operationsRepository,
    NarrativeService narratives,
    TimeProvider clock,
    ILogger<AiService> logger,
    Scope scope) : IAiService
{
    [LoggerMessage(1101, LogLevel.Information, "Assistant intent {Intent} answered by {Source}")]
    private static partial void Answered(ILogger logger, string intent, string source);

    internal const string LocalFallbackSource = "local-rule-engine";
    internal const string OutOfScopeIntent = "out-of-scope";
    internal const string OutOfScopeMessage =
        "I'm glad to help! I focus on your inventory workspace and can assist with stock levels, valuation, " +
        "low-stock alerts, demand forecasts, top sellers, open purchase orders, and pending approvals.";
    internal const string OutOfScopeMessageHindi =
        "मैं खुशी से मदद करूँगा! मैं आपके इन्वेंट्री वर्कस्पेस में स्टॉक, वैल्यूएशन, कम स्टॉक अलर्ट, मांग के पूर्वानुमान, " +
        "सबसे ज़्यादा बिकने वाले प्रोडक्ट, खुले खरीद ऑर्डर और बाकी मंज़ूरी से जुड़े सवालों में मदद कर सकता हूँ।";

    [GeneratedRegex(@"[\u0900-\u097F]")]
    private static partial Regex DevanagariScript();

    internal static bool IsHindi(string? text) =>
        !string.IsNullOrEmpty(text) && DevanagariScript().IsMatch(text);

    [GeneratedRegex(
        @"\b(delete|update|create|drop|remove|approve|reject|cancel|modify|insert|truncate|overwrite|adjust|reserve|dispatch)\b|(हटाओ|हटाएँ|डिलीट|बदलो|अपडेट|बनाओ|रद्द|नामंज़ूर)")]
    private static partial Regex WriteCommand();

    [GeneratedRegex(
        @"\b(inventory|warehouse|warehouses|site|sites|bin|zone|product|products|sku|skus|catalog|supplier|suppliers|vendor|customer|customers|transfer|transfers|shipment|shipments|shipped|delivery|reorder|count|counts|audit|report|reports|summary|overview|dashboard|status|health|metric|metrics|unit|units|valuation|stock|order|orders|po|purchase|sales|approval|approvals|pending|alert|alerts|forecast|demand|trend|seller|sellers|low|shortage|help)\b|(इन्वेंट्री|वेयरहाउस|गोदाम|प्रोडक्ट|उत्पाद|सप्लायर|ग्राहक|ट्रांसफर|ट्रांसफ़र|शिपमेंट|डिलीवरी|रिपोर्ट|सारांश|ओवरव्यू|डैशबोर्ड|मदद|स्टॉक|ऑर्डर|मंज़ूरी|मंजूरी|बाकी|खरीद|पूर्वानुमान|मांग)")]
    private static partial Regex AppScope();

    internal static string DetectIntent(string question)
    {
        var normalized = question.Trim().ToLowerInvariant();
        if (WriteCommand().IsMatch(normalized))
        {
            return "mutation-rejected";
        }
        if (normalized.Contains("forecast") || normalized.Contains("demand") ||
            normalized.Contains("पूर्वानुमान") || normalized.Contains("मांग")) return "demand-forecast";
        if (normalized.Contains("seller") || normalized.Contains("बिकने") || normalized.Contains("टॉप सेलर")) return "top-sellers";
        if (normalized.Contains("deliver") || normalized.Contains("still due") || normalized.Contains("डिलीवरी")) return "purchase-deliveries";
        if (normalized.Contains("approval") || normalized.Contains("pending") || normalized.Contains("alert") ||
            normalized.Contains("मंज़ूरी") || normalized.Contains("मंजूरी") || normalized.Contains("अनुमोदन") ||
            normalized.Contains("बाकी") || normalized.Contains("अलर्ट"))
        {
            return "pending-approvals";
        }
        if (normalized.Contains("low") || normalized.Contains("shortage") || normalized.Contains("reorder") ||
            normalized.Contains("stock") || normalized.Contains("valuation") ||
            normalized.Contains("स्टॉक") || normalized.Contains("कमी") || normalized.Contains("कीमत") || normalized.Contains("मूल्य"))
        {
            return "stock-valuation";
        }
        if (normalized.Contains("trend") || normalized.Contains("ट्रेंड"))
        {
            return "demand-forecast";
        }
        if (normalized.Contains("purchase") || normalized.Contains("order") ||
            normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("po") ||
            normalized.Contains("खरीद") || normalized.Contains("ऑर्डर"))
        {
            return "open-orders";
        }
        if (normalized.Contains("warehouse") || normalized.Contains("site") || normalized.Contains("bin") ||
            normalized.Contains("zone") || normalized.Contains("location") ||
            normalized.Contains("वेयरहाउस") || normalized.Contains("गोदाम") || normalized.Contains("जगह"))
        {
            return "warehouses";
        }
        if (normalized.Contains("supplier") || normalized.Contains("vendor") || normalized.Contains("सप्लायर"))
        {
            return "suppliers";
        }
        if (normalized.Contains("customer") || normalized.Contains("ग्राहक"))
        {
            return "customers";
        }
        return AppScope().IsMatch(normalized) ? "overview" : OutOfScopeIntent;
    }

    public async Task<AiAskResponse> AskAsync(
        AiAskRequest request,
        CancellationToken cancellationToken = default)
    {
        var hindi = IsHindi(request.Question);
        if (AiQueryPlanParser.IsBlocked(request.Question))
        {
            Answered(logger, OutOfScopeIntent, LocalFallbackSource);
            return new AiAskResponse(
                OutOfScopeIntent,
                LocalFallbackSource,
                hindi ? OutOfScopeMessageHindi : OutOfScopeMessage,
                []);
        }

        var intent = DetectIntent(request.Question);
        if (intent == "mutation-rejected")
        {
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                hindi
                    ? "मैं रीड-ओनली मोड में आपकी जानकारी देखने में खुशी से मदद कर सकता हूँ! नए रिकॉर्ड बनाने, मंज़ूरी देने या बदलाव करने के लिए कृपया वर्कस्पेस फ़ॉर्म का उपयोग करें।"
                    : "I'm happy to help you review your data in read-only mode! To create, approve, or update records, please use the workspace forms.",
                []);
        }
        if (intent == OutOfScopeIntent)
        {
            Answered(logger, intent, LocalFallbackSource);
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                hindi ? OutOfScopeMessageHindi : OutOfScopeMessage,
                []);
        }

        if (request.WarehouseId is Guid requested) scope.Demand(requested);
        var warehouse = request.WarehouseId ?? scope.Warehouse;
        var queryPlan = intent is "top-sellers" or "demand-forecast" or "purchase-deliveries" or "warehouses"
            ? null
            : AiQueryPlanParser.TryParse(request.Question);
        var response = queryPlan is not null
            ? await RunPlannedQueryAsync(queryPlan, warehouse, hindi, cancellationToken)
            : await AnswerAsync(intent, warehouse, request, hindi, cancellationToken);
        var result = await narratives.ExplainAsync(response, cancellationToken, request.Question.Trim());
        Answered(logger, result.Intent, result.Source);
        return result;
    }

    private async Task<AiAskResponse> RunPlannedQueryAsync(
        AiQueryPlan plan, Guid? warehouse, bool hindi, CancellationToken cancellationToken)
    {
        var table = await insightsRepository.RunQueryPlanAsync(plan, warehouse, cancellationToken);
        var count = table.Rows.Count;
        var filterNote = plan.Status is null ? string.Empty : $" ({plan.Status})";
        var answer = hindi
            ? $"{table.Title}{filterNote}: आपकी अनुमति के अनुसार {count} रिकॉर्ड मिले।"
            : $"Found {count} {table.Title.ToLowerInvariant()} record{(count == 1 ? "" : "s")}{filterNote} within your authorized access.";
        return new AiAskResponse("query-data", LocalFallbackSource, answer, [], table);
    }

    private static bool IsStockConcern(string question) =>
        question.Contains("low", StringComparison.OrdinalIgnoreCase)
        || question.Contains("shortage", StringComparison.OrdinalIgnoreCase)
        || question.Contains("reorder", StringComparison.OrdinalIgnoreCase)
        || question.Contains("कम", StringComparison.Ordinal)
        || question.Contains("कमी", StringComparison.Ordinal);

    private async Task<AiAskResponse> AnswerAsync(
        string intent, Guid? warehouse, AiAskRequest request, bool hindi, CancellationToken cancellationToken)
    {
        if (intent == "top-sellers")
            return AiContextTables.Sellers(await insightsRepository.TopSellers(
                warehouse, clock.GetUtcNow(), cancellationToken));

        if (intent == "stock-valuation" && IsStockConcern(request.Question))
            return AiContextTables.Stock(await insightsRepository.ReorderStock(
                warehouse, clock.GetUtcNow(), request.Question.Trim(), cancellationToken));

        if (intent == "purchase-deliveries")
            return AiContextTables.Deliveries(await insightsRepository.OutstandingDeliveries(warehouse, cancellationToken));

        if (intent == "warehouses")
        {
            var sites = (await administrationRepository.ListSites(warehouse, cancellationToken)).ToList();
            var warehouses = sites.Where(site => string.Equals(site.Kind, "Warehouse", StringComparison.OrdinalIgnoreCase)).ToList();
            var zones = sites.Count(site => string.Equals(site.Kind, "Zone", StringComparison.OrdinalIgnoreCase));
            var bins = sites.Count(site => string.Equals(site.Kind, "Bin", StringComparison.OrdinalIgnoreCase));
            var names = string.Join(", ", warehouses.Select(site => site.Name));
            var answer = hindi
                ? $"आपके पास कुल {warehouses.Count} वेयरहाउस, {zones} ज़ोन और {bins} बिन हैं{(warehouses.Count > 0 ? $": {names}।" : "।")}"
                : $"You have {warehouses.Count} warehouse{(warehouses.Count == 1 ? "" : "s")}, {zones} zone{(zones == 1 ? "" : "s")}, and {bins} bin{(bins == 1 ? "" : "s")}{(warehouses.Count > 0 ? $": {names}." : ".")}";
            var table = new AiDataTable(
                hindi ? "वेयरहाउस" : "Warehouses",
                hindi ? ["नाम", "प्रकार"] : ["Name", "Type"],
                sites.Select(site => (IReadOnlyList<string?>)[site.Name, site.Kind]).ToList(),
                hindi ? "आपके अधिकृत वेयरहाउस क्षेत्र के सभी सक्रिय स्थान।" : "All active locations in your authorized scope.");
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                answer,
                warehouses.Select(site => new AiInsightItem(site.Name, hindi ? "वेयरहाउस" : "Warehouse", hindi ? "सक्रिय स्थान" : "Active location")).ToList(),
                table);
        }

        if (intent == "suppliers")
        {
            var suppliers = (await supplierRepository.ListSuppliers(null, includeContacts: false, cancellationToken)).ToList();
            var names = string.Join(", ", suppliers.Select(supplier => supplier.Name));
            var answer = hindi
                ? $"आपके पास कुल {suppliers.Count} सक्रिय सप्लायर हैं{(suppliers.Count > 0 ? $": {names}।" : "।")}"
                : $"You have {suppliers.Count} active supplier{(suppliers.Count == 1 ? "" : "s")}{(suppliers.Count > 0 ? $": {names}." : ".")}";
            var table = new AiDataTable(
                hindi ? "सप्लायर" : "Suppliers",
                hindi ? ["सप्लायर", "लीड टाइम (दिन)"] : ["Supplier", "Lead time (days)"],
                suppliers.Select(supplier => (IReadOnlyList<string?>)[supplier.Name, supplier.LeadTimeDays.ToString(CultureInfo.InvariantCulture)]).ToList(),
                hindi ? "संपर्क विवरण गोपनीयता के लिए नहीं भेजे गए हैं।" : "Contact details are omitted for privacy.");
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                answer,
                suppliers.Select(supplier => new AiInsightItem(
                    supplier.Name,
                    hindi ? $"{supplier.LeadTimeDays} दिन" : $"{supplier.LeadTimeDays} days",
                    hindi ? "लीड टाइम" : "Lead time")).ToList(),
                table);
        }

        if (intent == "customers")
        {
            var customers = (await operationsRepository.ListCustomers(includeContacts: false, cancellationToken)).ToList();
            var answer = hindi
                ? $"आपके पास कुल {customers.Count} सक्रिय ग्राहक हैं।"
                : $"You have {customers.Count} active customer{(customers.Count == 1 ? "" : "s")}.";
            var table = new AiDataTable(
                hindi ? "ग्राहक" : "Customers",
                hindi ? ["ग्राहक", "उधार सीमा"] : ["Customer", "Credit limit"],
                customers.Select(customer => (IReadOnlyList<string?>)[customer.Name ?? "Customer", $"${customer.CreditLimit:N2}"]).ToList(),
                hindi ? "संपर्क विवरण गोपनीयता के लिए नहीं भेजे गए हैं।" : "Contact details are omitted for privacy.");
            return new AiAskResponse(
                intent,
                LocalFallbackSource,
                answer,
                customers.Select(customer => new AiInsightItem(
                    customer.Name ?? "Customer",
                    $"${customer.CreditLimit:N2}",
                    hindi ? "उधार सीमा" : "Credit limit")).ToList(),
                table);
        }

        if (intent == "demand-forecast")
        {
            var history = await insightsRepository.Demand(warehouse, clock.GetUtcNow(), cancellationToken);
            var answer = hindi
                ? (history.Count == 0
                    ? "पूर्वानुमान तैयार करने के लिए अभी और शिपमेंट डेटा एकत्र हो रहा है।"
                    : $"शिपमेंट मात्रा के आधार पर शीर्ष पाँच प्रोडक्ट। अगले {request.HorizonDays} दिनों का अनुमान पिछले रुझान पर आधारित है।")
                : (history.Count == 0
                    ? "More shipment history is being gathered to prepare a demand estimate."
                    : $"Up to five SKUs by shipped volume. Next {request.HorizonDays} days based on shipments, recent trend and prior-year demand when available.");
            return new AiAskResponse(intent, LocalFallbackSource, answer,
                history.Select(row =>
                {
                    var error = DemandForecast.AbsoluteError(row);
                    return new AiInsightItem(row.Sku,
                        hindi
                            ? $"{DemandForecast.Units(row, request.HorizonDays):0.##} यूनिट प्रति {(request.HorizonDays == 7 ? "सप्ताह" : $"{request.HorizonDays} दिन")}"
                            : $"{DemandForecast.Units(row, request.HorizonDays):0.##} units per {(request.HorizonDays == 7 ? "week" : $"{request.HorizonDays} days")}",
                        error.HasValue
                            ? (hindi ? $"पिछले 28 दिन: {row.Recent} भेजा गया" : $"Last 28 days: {row.Recent} shipped")
                            : (hindi ? "प्रारंभिक डेटा के आधार पर अनुमान।" : "Early estimate based on available history."),
                        error);
                }).ToList());
        }
        var summary = await insightsRepository.GetDashboardAsync(warehouse, cancellationToken);
        var valuationRows = intent == "stock-valuation"
            ? await insightsRepository.GetValuationReportAsync(warehouse, cancellationToken)
            : new List<ValuationReportRow>();
        var overviewSites = intent == "overview"
            ? (await administrationRepository.ListSites(warehouse, cancellationToken)).ToList()
            : [];
        var overviewWarehouses = overviewSites
            .Where(site => string.Equals(site.Kind, "Warehouse", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var overviewSuppliers = intent == "overview"
            ? (await supplierRepository.ListSuppliers(null, includeContacts: false, cancellationToken)).Count()
            : 0;
        var overviewCustomers = intent == "overview"
            ? (await operationsRepository.ListCustomers(includeContacts: false, cancellationToken)).Count()
            : 0;
        var overviewZones = overviewSites.Count(site => string.Equals(site.Kind, "Zone", StringComparison.OrdinalIgnoreCase));
        var overviewBins = overviewSites.Count(site => string.Equals(site.Kind, "Bin", StringComparison.OrdinalIgnoreCase));
        var warehouseNames = string.Join(", ", overviewWarehouses.Select(site => site.Name));
        var culture = CultureInfo.InvariantCulture;

        if (hindi)
        {
            return intent switch
            {
                "pending-approvals" => new AiAskResponse(
                    intent,
                    LocalFallbackSource,
                    $"अभी {summary.PendingApprovals} मंज़ूरी अनुरोध और {summary.OpenPurchaseOrders} खुले खरीद ऑर्डर आपकी समीक्षा के लिए तैयार हैं।",
                    [
                        new AiInsightItem("बाकी मंज़ूरी", summary.PendingApprovals.ToString(culture), "मंज़ूरी कतार में देखें"),
                        new AiInsightItem("खुले खरीद ऑर्डर", summary.OpenPurchaseOrders.ToString(culture), "सक्रिय खरीद ऑर्डर"),
                        new AiInsightItem("रास्ते में ट्रांसफ़र", summary.InTransitTransfers.ToString(culture), "वेयरहाउस के बीच जा रहा स्टॉक")
                    ]),
                "stock-valuation" => new AiAskResponse(
                    intent,
                    LocalFallbackSource,
                    $"आपके अधिकृत वेयरहाउस में कुल {summary.TotalOnHand} यूनिट स्टॉक मौजूद है ({summary.TotalAvailable} उपलब्ध, {summary.TotalReserved} बुक किया गया) और कुल अनुमानित मूल्य ${valuationRows.Sum(row => row.Valuation):N2} है।",
                    valuationRows
                        .OrderByDescending(row => row.Valuation)
                        .Take(5)
                        .Select(row => new AiInsightItem(
                            $"{row.ProductName} ({row.Sku})",
                            $"{row.OnHand} यूनिट",
                            $"मूल्य: ${row.Valuation:N2}"))
                        .ToList()),
                "open-orders" => new AiAskResponse(
                    intent,
                    LocalFallbackSource,
                    $"आपके पास अभी {summary.OpenPurchaseOrders} खुले खरीद ऑर्डर और {summary.OpenSalesOrders} खुले बिक्री ऑर्डर सक्रिय हैं।",
                    [
                        new AiInsightItem("खुले खरीद ऑर्डर", summary.OpenPurchaseOrders.ToString(culture), "खरीद ऑर्डर में प्रबंधित करें"),
                        new AiInsightItem("खुले बिक्री ऑर्डर", summary.OpenSalesOrders.ToString(culture), "बुक और शिपमेंट के लिए ट्रैक किए गए")
                    ]),
                _ => new AiAskResponse(
                    intent,
                    LocalFallbackSource,
                    $"इन्वेंट्री सारांश: {overviewWarehouses.Count} वेयरहाउस ({overviewZones} ज़ोन, {overviewBins} बिन){(warehouseNames.Length > 0 ? $" — {warehouseNames}" : "")}, {summary.ActiveProducts} सक्रिय प्रोडक्ट, {summary.TotalOnHand} कुल यूनिट ({summary.TotalAvailable} उपलब्ध, {summary.TotalReserved} बुक किया गया), {summary.OpenPurchaseOrders} खुले खरीद ऑर्डर, {summary.OpenSalesOrders} खुले बिक्री ऑर्डर, {summary.InTransitTransfers} रास्ते में ट्रांसफ़र, {summary.PendingApprovals} बाकी मंज़ूरी, {overviewSuppliers} सप्लायर और {overviewCustomers} ग्राहक।",
                    [
                        new AiInsightItem("वेयरहाउस", overviewWarehouses.Count.ToString(culture), warehouseNames.Length > 0 ? warehouseNames : $"{overviewZones} ज़ोन · {overviewBins} बिन"),
                        new AiInsightItem("मौजूद स्टॉक", summary.TotalOnHand.ToString(culture), $"{summary.TotalReserved} बुक किया गया"),
                        new AiInsightItem("उपलब्ध स्टॉक", summary.TotalAvailable.ToString(culture), "ऑर्डर या ट्रांसफ़र के लिए तैयार"),
                        new AiInsightItem("खुले ऑर्डर", $"{summary.OpenPurchaseOrders} PO · {summary.OpenSalesOrders} SO", $"{summary.InTransitTransfers} रास्ते में ट्रांसफ़र"),
                        new AiInsightItem("बाकी मंज़ूरी", summary.PendingApprovals.ToString(culture), "एडमिन समीक्षा के लिए तैयार"),
                        new AiInsightItem("सक्रिय प्रोडक्ट", summary.ActiveProducts.ToString(culture), $"{overviewSuppliers} सप्लायर · {overviewCustomers} ग्राहक")
                    ])
            };
        }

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
                $"You currently have {summary.OpenPurchaseOrders} open purchase orders and {summary.OpenSalesOrders} open sales orders.",
                [
                    new AiInsightItem("Open purchase orders", summary.OpenPurchaseOrders.ToString(culture), "Manage lifecycle in Purchase orders"),
                    new AiInsightItem("Open sales orders", summary.OpenSalesOrders.ToString(culture), "Tracked for reservation and shipment")
                ]),
            _ => new AiAskResponse(
                intent,
                LocalFallbackSource,
                $"Inventory overview: {overviewWarehouses.Count} warehouse{(overviewWarehouses.Count == 1 ? "" : "s")} ({overviewZones} zones, {overviewBins} bins{(warehouseNames.Length > 0 ? $": {warehouseNames}" : "")}), {summary.ActiveProducts} active SKUs, {summary.TotalOnHand} units on hand ({summary.TotalAvailable} available, {summary.TotalReserved} reserved), {summary.OpenPurchaseOrders} open purchase orders, {summary.OpenSalesOrders} open sales orders, {summary.InTransitTransfers} in-transit transfers, {summary.PendingApprovals} pending approvals, {overviewSuppliers} suppliers, and {overviewCustomers} customers.",
                [
                    new AiInsightItem("Warehouses", overviewWarehouses.Count.ToString(culture), warehouseNames.Length > 0 ? warehouseNames : $"{overviewZones} zones · {overviewBins} bins"),
                    new AiInsightItem("On-hand units", summary.TotalOnHand.ToString(culture), $"{summary.TotalReserved} reserved"),
                    new AiInsightItem("Available units", summary.TotalAvailable.ToString(culture), "Ready for orders or transfers"),
                    new AiInsightItem("Open orders", $"{summary.OpenPurchaseOrders} PO · {summary.OpenSalesOrders} SO", $"{summary.InTransitTransfers} transfers in transit"),
                    new AiInsightItem("Pending approvals", summary.PendingApprovals.ToString(culture), "Needs administrator decision"),
                    new AiInsightItem("Active SKUs", summary.ActiveProducts.ToString(culture), $"{overviewSuppliers} suppliers · {overviewCustomers} customers")
                ])
        };
    }
}
