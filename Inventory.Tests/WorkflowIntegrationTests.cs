using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Api;
using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Tests;

public sealed class WorkflowIntegrationTests : IAsyncLifetime, IAsyncDisposable
{
    private readonly TestDatabase store = new("OmsTestStock");
    private WebApplicationFactory<Program> factory = null!;
    private HttpClient client = null!;
    private Guid siteId;
    private Guid productId;

    public async Task InitializeAsync()
    {
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Local")
                .UseSetting("ConnectionStrings:Inventory", store.Connection));
        client = factory.CreateClient();
        client.BaseAddress = new Uri("http://localhost/api/v1/");
        using var scope = factory.Services.CreateScope();
        var inventory = scope.ServiceProvider.GetRequiredService<InventoryContext>();
        await store.InitializeAsync(inventory);
        var password = Guid.NewGuid().ToString("N") + "!Aa1";
        var username = "operator";
        await Post("auth/register", new { username, password, email = "operator@example.test" });
        var user = await inventory.Users.SingleAsync();
        user.Access = AccessRole.Admin;
        await inventory.SaveChangesAsync();
        var login = await Post("auth/login", new { username, password });
        var session = await login.Content.ReadFromJsonAsync<SessionInfo>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
        siteId = await Create("administration/sites", new { name = "North" });
        productId = await Create("catalog", new ProductInput("SKU1", "Bolt", "Parts", "EA", 5));
        await Create("inventory/opening", new StockWrite(productId, siteId, 10, Guid.NewGuid()));
    }

    private async Task<HttpResponseMessage> Post(string route, object body)
    {
        var response = await client.PostAsJsonAsync(route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} returned {response.StatusCode}");
        return response;
    }

    private async Task<Guid> Create(string route, object body)
    {
        var response = await Post(route, body);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task AssertSingleCommit(string route, object input)
    {
        var responses = await Task.WhenAll(client.PostAsJsonAsync(route, input), client.PostAsJsonAsync(route, input));
        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
    }

    private async Task AssertStock(Guid site, int physical, int held)
    {
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<InventoryContext>();
        var balance = await database.Balances.SingleAsync(row => row.SiteId == site);
        Assert.Equal(physical, balance.OnHand);
        Assert.Equal(held, balance.Reserved);
        var movements = database.Movements.Where(row => row.SiteId == site);
        Assert.Equal(physical, await movements.SumAsync(row => row.Delta));
        Assert.Equal(held, await movements.SumAsync(row => row.Held));
    }

    [Fact]
    public async Task DuplicateSkuReservationReplayAndOversellPreserveLedger()
    {
        var duplicate = await client.PostAsJsonAsync("catalog", new ProductInput("sku1", "Other", "Parts", "EA", 7));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var request = new StockWrite(productId, siteId, 9, Guid.NewGuid());
        var first = await Create("inventory/reserve", request);
        Assert.Equal(first, await Create("inventory/reserve", request));
        var rejected = await client.PostAsJsonAsync("inventory/reserve", request with { Reference = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        await AssertStock(siteId, 10, 9);
        await Post("inventory/release", request with { Reference = Guid.NewGuid() });
        await AssertStock(siteId, 10, 0);
        var page = await client.GetAsync("catalog?page=1&pageSize=1");
        Assert.True(page.IsSuccessStatusCode);
        Assert.Single((await page.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
        Assert.NotEmpty((await client.GetFromJsonAsync<JsonElement>("audit")).EnumerateArray());
    }

    [Fact]
    public async Task TransferConservesStockAcrossDispatchAndReceipt()
    {
        var destination = await Create("administration/sites", new { name = "South" });
        var id = await Create("transfers", new TransferInput(productId, siteId, destination, 3, Guid.NewGuid()));
        var pending = await Create("transfers", new TransferInput(productId, siteId, destination, 2, Guid.NewGuid()));
        await AssertStock(siteId, 10, 5);
        await AssertSingleCommit($"transfers/{pending}/cancel", new { });
        var transfers = await client.GetFromJsonAsync<TransferView[]>("transfers");
        Assert.Contains(transfers!, item => item.Id == pending && item.Status == "Cancelled" && item.LastTransitionAt >= item.RequestedAt);
        await AssertStock(siteId, 10, 3);
        await Post($"transfers/{id}/approve", new { });
        await AssertSingleCommit($"transfers/{id}/dispatch", new { });
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"transfers/{id}/cancel", new { })).StatusCode);
        await AssertStock(siteId, 7, 0);
        await Post($"transfers/{id}/receive", new ReceiveTransferInput(2, Guid.NewGuid()));
        await AssertStock(destination, 2, 0);
        var excess = await client.PostAsJsonAsync($"transfers/{id}/receive", new ReceiveTransferInput(2, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, excess.StatusCode);
        await Post($"transfers/{id}/receive", new ReceiveTransferInput(1, Guid.NewGuid()));
        await AssertStock(destination, 3, 0);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"transfers/{id}/dispatch", new { })).StatusCode);
    }

    [Fact]
    public async Task OrderReservesAndShipsOnlyOnce()
    {
        var customer = await Create("customers", new CustomerInput("Fixture", "fixture@example.test", 100));
        using var scope = factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<InventoryContext>().Customers.SingleAsync();
        Assert.Equal("Fixture", stored.Name);
        Assert.Equal("fixture@example.test", stored.Email);
        Assert.Contains("fixture@example.test", await client.GetStringAsync("customers"));
        var duplicate = await client.PostAsJsonAsync("customers", new CustomerInput("Other", "FIXTURE@example.test", 100));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var id = await Create("orders", new SalesOrderInput(customer, siteId, productId, 7, 5, Guid.NewGuid()));
        await AssertStock(siteId, 10, 7);
        await AssertSingleCommit($"orders/{id}/ship", new { });
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"orders/{id}/ship", new { })).StatusCode);
        await AssertStock(siteId, 3, 0);
        var response = await Post("ai/ask", new AiAskRequest("Forecast demand"));
        var dashboard = await client.GetFromJsonAsync<DashboardSummary>("dashboard");
        Assert.Equal(7, dashboard!.ShippedLast30Days);
        Assert.Equal(0, dashboard.ShippedPrior30Days);
        Assert.Equal(15m, dashboard.StockValue);
        var audit = await client.GetFromJsonAsync<AuditView[]>($"audit?recordId={id}&action=Update");
        Assert.NotEmpty(audit!);
        Assert.All(audit!, row => Assert.Equal(id, row.RecordId));
        var rows = await client.GetFromJsonAsync<ActivityRow[]>("reports/activity?days=90");
        Assert.Equal(7, Assert.Single(rows!).Shipped);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("reports/activity?days=0")).StatusCode);
        var top = await Post("ai/ask", new AiAskRequest("Top sellers"));
        var ranking = (await top.Content.ReadFromJsonAsync<AiAskResponse>())!;
        Assert.Equal("7", Assert.Single(ranking.Insights).Value);
        Assert.Equal(["SKU", "Product", "Units shipped"], ranking.DataTable!.Columns);
        Assert.Equal("7", Assert.Single(ranking.DataTable.Rows)[2]);
        var forecast = await response.Content.ReadFromJsonAsync<AiAskResponse>();
        Assert.Equal("1.75 units per week", Assert.Single(forecast!.Insights).Value);
    }

    [Fact]
    public async Task CountRequiresFreshSnapshotAndPostsOnce()
    {
        var input = new CycleCountInput(siteId, productId, 7, "Damage", Guid.NewGuid());
        var old = await Create("adjustments", input with { Reference = Guid.NewGuid() });
        await Post("inventory/reserve", new StockWrite(productId, siteId, 1, Guid.NewGuid()));
        await Post("inventory/release", new StockWrite(productId, siteId, 1, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"counts/{old}/approve", null)).StatusCode);
        await AssertStock(siteId, 10, 0);
        var first = await Create("counts", input);
        var stale = await Create("counts", input with { Reference = Guid.NewGuid() });
        await Post($"counts/{first}/approve", new { });

        await AssertStock(siteId, 7, 0);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"counts/{stale}/approve", new { })).StatusCode);
    }

    [Fact]
    public async Task ReceiptReplayCannotInflatePurchaseTotals()
    {
        var supplier = await Create("suppliers", new SupplierInput("Fixture", "Test", "supplier@example.test", 2));
        await Post($"suppliers/{supplier}/prices", new SupplierPriceInput(productId, 3, new DateOnly(2025, 1, 1), null));
        (await client.GetAsync($"suppliers/{supplier}/prices/effective?productId={productId}&asOfDate=2025-01-02")).EnsureSuccessStatusCode();
        (await client.GetAsync($"suppliers/{supplier}/scorecard")).EnsureSuccessStatusCode();
        var id = await Create("purchase-orders", new PurchaseOrderInput(supplier, siteId, productId, 10, 3, Guid.NewGuid()));
        await Post("rules", new RuleInput("PoApprovalAmount", 20, "USD", "Threshold"));
        await Post($"purchase-orders/{id}/submit", new { });
        var blocked = await client.PostAsJsonAsync($"purchase-orders/{id}/approve", new { });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var queue = await client.GetFromJsonAsync<JsonElement[]>("rules/approvals");
        var approvalId = Assert.Single(queue!).GetProperty("id").GetGuid();
        await Post($"rules/approvals/{approvalId}/decide", new ApprovalDecisionInput(true, "Checked", 1));
        foreach (var step in new[] { "approve", "send" }) await Post($"purchase-orders/{id}/{step}", new { });
        var receipt = new ReceivePurchaseOrderInput(3, Guid.NewGuid());
        await AssertSingleCommit($"purchase-orders/{id}/receive", receipt);
        var replay = await client.PostAsJsonAsync($"purchase-orders/{id}/receive", receipt);
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        await Post($"purchase-orders/{id}/receive", new ReceivePurchaseOrderInput(7, Guid.NewGuid()));
        await Post($"purchase-orders/{id}/return", new ReturnPurchaseOrderInput(1, Guid.NewGuid()));
        await AssertStock(siteId, 19, 0);
        var metrics = await client.GetFromJsonAsync<SupplierScorecard>($"suppliers/{supplier}/scorecard");
        var supplierRows = await client.GetFromJsonAsync<SupplierActivity[]>("reports/suppliers");
        Assert.Equal(10, Assert.Single(supplierRows!).Received);
        Assert.Equal(2, metrics!.TotalDeliveries);
        Assert.Equal(50m, metrics.CompleteQuantityPercent);
    }

    [Fact]
    public async Task StockAndHistoryPageAfterApplyingFilters()
    {
        var secondSite = await Create("administration/sites", new SiteInput("West", null));
        await Create("inventory/opening", new StockWrite(productId, secondSite, 4, Guid.NewGuid()));
        await Post("inventory/reserve", new StockWrite(productId, siteId, 1, Guid.NewGuid()));

        var first = await client.GetAsync("inventory?page=1&pageSize=1");
        var second = await client.GetAsync("inventory?page=2&pageSize=1");
        Assert.Equal("2", Assert.Single(first.Headers.GetValues("X-Total-Pages")));
        var firstRow = Assert.Single((await first.Content.ReadFromJsonAsync<BalanceView[]>())!);
        var secondRow = Assert.Single((await second.Content.ReadFromJsonAsync<BalanceView[]>())!);
        Assert.NotEqual(firstRow.SiteId, secondRow.SiteId);

        var selected = await client.GetFromJsonAsync<BalanceView[]>($"inventory?productId={productId}&siteId={secondSite}&pageSize=1");
        Assert.Equal(4, Assert.Single(selected!).Available);

        var ledger = await client.GetAsync($"inventory/ledger?productId={productId}&page=2&pageSize=1");
        Assert.Equal("3", Assert.Single(ledger.Headers.GetValues("X-Total-Count")));
        Assert.Single((await ledger.Content.ReadFromJsonAsync<LedgerView[]>())!);

        var audit = await client.GetAsync("audit?action=Create&page=2&pageSize=1");
        Assert.Equal("2", Assert.Single(audit.Headers.GetValues("X-Page")));
        Assert.Equal("Create", Assert.Single((await audit.Content.ReadFromJsonAsync<AuditView[]>())!).Action);
    }

    [Fact]
    public async Task RejectsSalesOrderWithoutEnoughStockAndPreservesAvailability()
    {
        var customer = await Create("customers", new CustomerInput("North Retail", "north@example.test", 1000));
        var request = new SalesOrderInput(customer, siteId, productId, 11, 5, Guid.NewGuid(), AllowBackorder: false);
        var rejected = await client.PostAsJsonAsync("orders", request);

        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        await AssertStock(siteId, 10, 0);
        Assert.Empty((await client.GetFromJsonAsync<SalesOrderView[]>("orders"))!);
    }

    [Fact]
    public async Task RulesReportsDashboardAndAssistantUseSavedData()
    {
        await Post("rules", new RuleInput("PoApprovalAmount", 10, "USD", "Supervisor approval"));
        var result = await Post("rules/evaluate", new RuleEvaluationRequest("PoApprovalAmount", 11, Guid.NewGuid(), siteId));
        var approval = await result.Content.ReadFromJsonAsync<RuleEvaluationResult>();
        Assert.True(approval!.RequiresApproval);
        var route = $"rules/approvals/{approval.ApprovalRequestId}/decide";
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(route, new ApprovalDecisionInput(true, "Checked", 2))).StatusCode);
        await AssertSingleCommit(route, new ApprovalDecisionInput(true, "Checked", 1));
        var summary = await client.GetFromJsonAsync<DashboardSummary>("dashboard");
        Assert.Equal(10, summary!.TotalAvailable);
        var rows = await client.GetFromJsonAsync<ValuationReportRow[]>("reports/valuation");
        Assert.Equal(50, Assert.Single(rows!).Valuation);
        Assert.Contains("SKU1", await client.GetStringAsync("reports/valuation/export"));
        var response = await Post("ai/ask", new AiAskRequest("Delete stock"));
        Assert.Equal("mutation-rejected", (await response.Content.ReadFromJsonAsync<AiAskResponse>())!.Intent);
    }

    [Fact]
    public async Task EnforcesWarehouseScopeAndRejectsInvalidWrites()
    {
        var foreign = await Create("administration/sites", new { name = "West" });
        await Create("inventory/opening", new StockWrite(productId, foreign, 2, Guid.NewGuid()));
        var source = await Create("transfers", new TransferInput(productId, foreign, siteId, 1, Guid.NewGuid()));
        await Post($"transfers/{source}/approve", new { });
        var password = Guid.NewGuid().ToString("N") + "!Aa1";
        await Post("rules", new RuleInput("PoApprovalAmount", 10, "USD", "Supervisor approval"));
        await Post("rules/evaluate", new RuleEvaluationRequest("PoApprovalAmount", 11, Guid.NewGuid(), foreign));
        Assert.Equal(1, (await client.GetFromJsonAsync<DashboardSummary>("dashboard"))!.PendingApprovals);
        var username = "manager";
        var recovery = new { email = "operator@example.test" };
        var reset = await Post("auth/admin-reset", recovery);
        Assert.NotNull((await reset.Content.ReadFromJsonAsync<ForgotPasswordResponse>())!.ResetToken);
        await Post("auth/register", new { username, password, email = "manager@example.test" });
        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<InventoryContext>().Users.SingleAsync(item => item.UserName == username);
        var assigned = await client.PutAsJsonAsync($"administration/users/{user.Id}", new Assignment("WarehouseAdmin", siteId, false));
        assigned.EnsureSuccessStatusCode();
        var login = await Post("auth/login", new { username, password });
        var session = await login.Content.ReadFromJsonAsync<SessionInfo>();
        client.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"administration/sites?warehouseId={foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"transfers/{source}/dispatch", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("audit")).StatusCode);
        Assert.Equal(0, (await client.GetFromJsonAsync<DashboardSummary>("dashboard"))!.PendingApprovals);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"reports/activity?warehouseId={foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"reports/valuation?warehouseId={foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"reports/valuation/export?warehouseId={foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("ai/ask", new AiAskRequest("low stock", foreign))).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("rules/approvals"))!);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("auth/admin-reset", recovery)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("inventory/opening",
            new StockWrite(productId, siteId, 0, Guid.NewGuid()))).StatusCode);
        await AssertStock(siteId, 10, 0);
    }

    [Fact]
    public async Task BrunoCoversEveryPublishedOperation()
    {
        var root = factory.Services.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
        var collection = Path.Combine(root, "..", "bruno");
        var requests = Directory.EnumerateFiles(collection, "*.yml", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .Select(text => System.Text.RegularExpressions.Regex.Match(text,
                @"(?im)^\s*method:\s*(get|post|put|delete|patch)\s+url:\s*[""']?\{\{baseUrl\}\}/api/\{\{apiVersion\}\}/([^?""'\s]+)"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value.ToLowerInvariant() + " " +
                System.Text.RegularExpressions.Regex.Replace(match.Groups[2].Value, @"\{\{[^}]+\}\}", "{}"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var swagger = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        foreach (var path in swagger.GetProperty("paths").EnumerateObject())
        {
            var route = path.Name["/api/v1/".Length..];
            foreach (var operation in path.Value.EnumerateObject())
            {
                if (operation.Name == "parameters") continue;
                Assert.Contains(operation.Value.GetProperty("responses").EnumerateObject(),
                    response => response.Name.StartsWith('2'));
                var routes = route == "inventory/{actionName}"
                    ? new[] { "inventory/opening", "inventory/reserve", "inventory/release" }
                    : new[] { System.Text.RegularExpressions.Regex.Replace(route, @"\{[^}]+\}", "{}") };
                foreach (var resource in routes)
                {
                    Assert.Contains($"{operation.Name} {resource}", requests);
                }
            }
        }
    }

    [Fact]
    public async Task ConcurrentReservationsDoNotOversellAndRollbackTheRejectedMovement()
    {
        var requests = Enumerable.Range(0, 2)
            .Select(_ => new StockWrite(productId, siteId, 8, Guid.NewGuid())).ToArray();
        var responses = await Task.WhenAll(requests.Select(input =>
            client.PostAsJsonAsync("inventory/reserve", input)));
        Assert.Single(responses, response => response.IsSuccessStatusCode);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        await AssertStock(siteId, 10, 8);
        var winner = Array.FindIndex(responses, response => response.IsSuccessStatusCode);
        await Post("inventory/reserve", requests[winner]);
        await AssertStock(siteId, 10, 8);
    }

    [Fact]
    public async Task ValuationContainsEveryRowAndEscapesHostileSpreadsheetInput()
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<InventoryContext>();
        using var audit = new Inventory.Api.Helpers.OfflineAuditScope(scope.ServiceProvider, "report-fixture");
        for (var index = 0; index < 500; index++)
        {
            var product = new Product { Sku = $"MULTI{index}", Name = "=42", Category = "Parts", Unit = "EA", Price = 2 };
            context.Products.Add(product);
            context.Balances.Add(new Balance { SiteId = siteId, WarehouseId = siteId, ProductId = product.Id, OnHand = 1 });
        }
        await context.SaveChangesAsync();
        var rows = await client.GetFromJsonAsync<ValuationReportRow[]>("reports/valuation");
        Assert.Equal(501, rows!.Length);
        Assert.Equal(1050m, rows.Sum(row => row.Valuation));
        var csv = await client.GetStringAsync("reports/valuation/export");
        Assert.Contains("\"'=42\"", csv);
        Assert.Equal(502, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public async Task BackorderPartialDispatchCancellationAndReturnReconcile()
    {
        var customer = await Create("customers", new CustomerInput("Example", "sales@example.test", 200));
        (await client.PutAsJsonAsync($"customers/{customer}", new CustomerInput("Updated", "updated@example.test", 200))).EnsureSuccessStatusCode();
        var denied = await client.PostAsJsonAsync("orders", new SalesOrderInput(customer, siteId, productId, 11, 2, Guid.NewGuid(), false));
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);
        var order = await Create("orders", new SalesOrderInput(customer, siteId, productId, 11, 2, Guid.NewGuid()));
        var root = $"orders/{order}";
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"{root}/allocate", new { })).StatusCode);
        await AssertStock(siteId, 10, 0);
        var count = await Create("counts", new CycleCountInput(siteId, productId, 12, "Recount", Guid.NewGuid()));
        await Post($"counts/{count}/approve", new { });
        await Post($"{root}/allocate", new { });
        await AssertStock(siteId, 12, 11);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"{root}/pack", null)).StatusCode);
        await Post($"{root}/pick", new { });
        await Post($"{root}/pack", new { });
        var shipment = new OrderMovement(4, Guid.NewGuid());
        await AssertSingleCommit($"{root}/dispatch", shipment);
        await AssertStock(siteId, 8, 7);
        await Post($"{root}/cancel", new { });
        await AssertStock(siteId, 8, 0);
        var invalid = await client.PostAsJsonAsync($"{root}/return", new OrderMovement(5, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        await AssertSingleCommit($"{root}/writeoff", new OrderMovement(2, Guid.NewGuid()));
        await AssertStock(siteId, 8, 0);
        await AssertSingleCommit($"{root}/return", new OrderMovement(2, Guid.NewGuid()));
        await AssertStock(siteId, 10, 0);
    }

    [Fact]
    public async Task RoleChangesRevokePriorAccessAndLimitContactsAndWarehouseTotals()
    {
        var foreign = await Create("administration/sites", new { name = "West" });
        await Create("inventory/opening", new StockWrite(productId, foreign, 5, Guid.NewGuid()));
        await Create("suppliers", new SupplierInput("Example", "Example", "supplier@example.test", 1));
        await Create("customers", new CustomerInput("Example", "customer@example.test", 100));
        var password = Guid.NewGuid().ToString("N") + "!Aa1";
        var username = "rolecheck";
        await Post("auth/register", new { username, password, email = "rolecheck@example.test" });
        using var scope = factory.Services.CreateScope();
        var account = await scope.ServiceProvider.GetRequiredService<InventoryContext>().Users.SingleAsync(row => row.UserName == username);
        using var member = factory.CreateClient();
        member.BaseAddress = client.BaseAddress;
        foreach (var role in Enum.GetValues<AccessRole>())
        {
            var scoped = role == AccessRole.WarehouseAdmin;
            var assignment = new Assignment(role.ToString(), scoped ? siteId : null, false);
            (await client.PutAsJsonAsync($"administration/users/{account.Id}", assignment)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Unauthorized, (await member.GetAsync("dashboard")).StatusCode);
            var login = await member.PostAsJsonAsync("auth/login", new { username, password });
            var session = await login.Content.ReadFromJsonAsync<SessionInfo>();
            member.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
            var summary = await member.GetFromJsonAsync<DashboardSummary>("dashboard");
            Assert.Equal(scoped ? 10 : 15, summary!.TotalOnHand);
            var suppliers = await member.GetStringAsync("suppliers");
            var customers = await member.GetStringAsync("customers");
            Assert.Equal(role is AccessRole.Admin or AccessRole.Buyer, suppliers.Contains("supplier@example.test"));
            Assert.Equal(role is AccessRole.Admin or AccessRole.Seller, customers.Contains("customer@example.test"));
        }
    }

    [Fact]
    public async Task MainRecoveryRequiresVerifiedAdministratorAndRevokesSessions()
    {
        await using var main = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Main")
            .UseSetting("Identity:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64))));
        using var browser = main.CreateClient();
        browser.BaseAddress = new Uri("https://localhost/api/v1/");
        var password = Guid.NewGuid().ToString("N") + "!Aa1";
        var email = "reset@example.test";
        var username = "resetuser";
        (await browser.PostAsJsonAsync("auth/register", new { email, username, password })).EnsureSuccessStatusCode();
        var forgot = await browser.PostAsJsonAsync("auth/forgot-password", new { email });
        Assert.Null((await forgot.Content.ReadFromJsonAsync<ForgotPasswordResponse>())!.ResetToken);
        var login = await browser.PostAsJsonAsync("auth/login", new { username, password });
        var session = await login.Content.ReadFromJsonAsync<SessionInfo>();
        browser.DefaultRequestHeaders.Authorization = new("Bearer", session!.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("auth/admin-reset", new { email })).StatusCode);
        var issued = await Post("auth/admin-reset", new { email });
        var token = (await issued.Content.ReadFromJsonAsync<ForgotPasswordResponse>())!.ResetToken;
        var reset = new { email, token, newPassword = Guid.NewGuid().ToString("N") + "!Aa1" };
        (await browser.PostAsJsonAsync("auth/reset-password", reset)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("auth/reset-password", reset)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsync("auth/refresh", null)).StatusCode);
    }

    ValueTask IAsyncDisposable.DisposeAsync() => new(DisposeAsync());

    public async Task DisposeAsync()
    {
        client?.Dispose();
        await factory.DisposeAsync();
        await store.DisposeAsync();
    }
}
