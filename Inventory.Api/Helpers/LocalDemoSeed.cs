using System.Security.Claims;
using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

/// <summary>Populates a fresh Local database through the application workflows.</summary>
internal static class LocalDemoSeed
{
    internal const string Command = "--seed-local-demo";
    private const string OpeningMovement = "opening";
    private const string ExampleDomain = "example.test";

    internal static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsEnvironment("Local"))
            throw new InvalidOperationException("Demo seeding is available only in Local.");

        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var users = services.GetRequiredService<UserManager<Account>>();
        var inventory = services.GetRequiredService<InventoryContext>();
        if (await users.Users.AnyAsync() || await inventory.Sites.AnyAsync())
            throw new InvalidOperationException("Demo seeding requires a fresh database.");

        var adminEmail = app.Configuration["Identity:BootstrapEmail"];
        ArgumentException.ThrowIfNullOrWhiteSpace(adminEmail);
        var password = Console.ReadLine();
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        var admin = await CreateAccountAsync(users, "gopesh.admin", adminEmail, AccessRole.Admin, password);
        var context = services.GetRequiredService<IHttpContextAccessor>();
        context.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", admin.Id), new Claim(ClaimTypes.Role, nameof(AccessRole.Admin))],
                authenticationType: nameof(LocalDemoSeed)))
        };

        try
        {
            var administration = services.GetRequiredService<IAdministrationService>();
            var north = await CreateLocationAsync(administration, "North Distribution Center", "Office supplies", "A-01");
            var south = await CreateLocationAsync(administration, "South Fulfillment Center", "Packing supplies", "B-02");

            await SeedInventoryAsync(services, north, south);

            await CreateAccountAsync(users, "gopesh.warehouse", $"gopesh.warehouse@{ExampleDomain}",
                AccessRole.WarehouseAdmin, password, north.Warehouse);
            await CreateAccountAsync(users, "gopesh.buyer", $"gopesh.buyer@{ExampleDomain}", AccessRole.Buyer, password);
            await CreateAccountAsync(users, "gopesh.seller", $"gopesh.seller@{ExampleDomain}", AccessRole.Seller, password);
            await CreateAccountAsync(users, "gopesh.user", $"gopesh.user@{ExampleDomain}", AccessRole.User, password);
        }
        finally
        {
            context.HttpContext = null;
        }
    }

    private static async Task<Account> CreateAccountAsync(
        UserManager<Account> users, string username, string email, AccessRole role, string password,
        Guid? warehouse = null)
    {
        var account = new Account { UserName = username, Email = email, Access = role, WarehouseId = warehouse };
        var result = await users.CreateAsync(account, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Demo account creation failed for {username}.");
        return account;
    }

    private static async Task<(Guid Warehouse, Guid Location)> CreateLocationAsync(
        IAdministrationService administration, string warehouseName, string zoneName, string locationName)
    {
        var warehouse = Require(await administration.Create(new SiteInput(warehouseName, null)));
        var zone = Require(await administration.Create(new SiteInput(zoneName, warehouse)));
        var location = Require(await administration.Create(new SiteInput(locationName, zone)));
        return (warehouse, location);
    }

    private static async Task SeedInventoryAsync(
        IServiceProvider services, (Guid Warehouse, Guid Location) north, (Guid Warehouse, Guid Location) south)
    {
        var catalog = services.GetRequiredService<ICatalogService>();
        var stock = services.GetRequiredService<IInventoryService>();
        var suppliers = services.GetRequiredService<ISupplierService>();
        var operations = services.GetRequiredService<IOperationsService>();
        var products = new[]
        {
            new ProductInput("PAPER-A4-500", "A4 copy paper (500 sheets)", "Office supplies", "ream", 6.50m),
            new ProductInput("BOX-305", "Shipping carton (305 mm)", "Packaging", "each", 2.75m),
            new ProductInput("TAPE-48", "Clear packing tape (48 mm)", "Packaging", "roll", 3.40m)
        };
        var supplier = await suppliers.Save(
            new SupplierInput("Harbor Office & Packaging Supply", "Sales Desk", $"orders.harbor@{ExampleDomain}", 5), null);
        var customer = Require(await operations.CreateCustomer(
            new CustomerInput("Lakeside Retail Co.", $"purchasing.lakeside@{ExampleDomain}", 5_000m)));
        var effectiveDate = DateOnly.FromDateTime(services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime);

        foreach (var product in products)
        {
            var productId = await catalog.Save(product, null);
            await suppliers.AddPrice(supplier, new SupplierPriceInput(
                productId, decimal.Round(product.Price * 0.7m, 2), effectiveDate, null));
            await catalog.Limits(new Thresholds(productId, north.Warehouse, 10, 25, 240));
            await catalog.Limits(new Thresholds(productId, south.Warehouse, 5, 15, 120));
            await stock.Post(OpeningMovement, new StockWrite(productId, north.Location, 80, Guid.NewGuid()));
            await stock.Post(OpeningMovement, new StockWrite(productId, south.Location, 8, Guid.NewGuid()));

            if (product == products[0])
                Require(await operations.CreateOrder(
                    new SalesOrderInput(customer, north.Location, productId, 12, product.Price, Guid.NewGuid())));
        }
    }

    private static Guid Require(Result<Guid> result) =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error!.Message);
}
