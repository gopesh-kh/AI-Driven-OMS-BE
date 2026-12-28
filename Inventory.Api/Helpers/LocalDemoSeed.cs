using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

/// <summary>Adds repeatable, non-conflicting showcase records to AiDrivenOmsDemoLocal without modifying existing accounts.</summary>
internal static partial class LocalDemoSeed
{
    internal const string Command = "--seed-local-demo";
    private const string DemoDatabase = "AiDrivenOmsDemoLocal";
    private const string DemoDomain = "inventory.example.test";

    private sealed record DemoLocation(Guid Warehouse, Guid Location, Guid SecondaryLocation);

    internal static async Task RunAsync(WebApplication app)
    {
        if (!app.Environment.IsEnvironment("Local"))
            throw new InvalidOperationException("Demo seeding is available only in Local.");

        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var inventory = services.GetRequiredService<InventoryContext>();
        var connection = inventory.Database.GetDbConnection();
        if (!IsDemoDatabase(connection.DataSource, connection.Database))
        {
            throw new InvalidOperationException("Demo seeding requires AiDrivenOmsDemoLocal on SQL Server LocalDB.");
        }

        var users = services.GetRequiredService<UserManager<Account>>();
        var admin = await users.Users.AsNoTracking()
            .Where(user => user.Access == AccessRole.Admin && !user.Disabled)
            .OrderBy(user => user.UserName)
            .FirstOrDefaultAsync();

        if (admin is null)
        {
            var password = Console.ReadLine();
            ArgumentException.ThrowIfNullOrWhiteSpace(password);
            admin = await CreateFallbackAdminAsync(users, password);
        }

        var accessor = services.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim("sub", admin.Id), new Claim(ClaimTypes.Role, nameof(AccessRole.Admin))],
                authenticationType: nameof(LocalDemoSeed)))
        };

        try
        {
            var locations = await SeedLocationsAsync(services, inventory, users);
            var catalog = await SeedCatalogAsync(services, inventory, locations);
            await SeedTransactionsAsync(services, inventory, locations, catalog);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    private static async Task<Account> CreateFallbackAdminAsync(UserManager<Account> users, string password)
    {
        const string username = "demo.admin";
        var account = new Account { UserName = username, Email = $"{username}@{DemoDomain}", Access = AccessRole.Admin };
        var result = await users.CreateAsync(account, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Demo account creation failed for {username}.");
        return account;
    }

    internal static bool IsDemoDatabase(string source, string database) =>
        string.Equals(database, DemoDatabase, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(source, @"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase);

    private static Guid Reference(string recordKey) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"inventory-showcase:{recordKey}")).AsSpan(0, 16));

    private static Guid Require(Result<Guid> result) =>
        result.IsSuccess ? result.Value : throw new InvalidOperationException(result.Error!.Message);

    private static void Require(Result result)
    {
        if (!result.IsSuccess) throw new InvalidOperationException(result.Error!.Message);
    }
}
