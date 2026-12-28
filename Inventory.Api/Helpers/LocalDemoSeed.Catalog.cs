using Inventory.Api.Dtos;
using Inventory.Api.Persistence;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Helpers;

internal static partial class LocalDemoSeed
{
    private sealed record DemoCatalog(Guid[] Products, Guid[] Suppliers, Guid[] Customers);

    private static readonly (string Name, Guid FallbackId, string ZoneA, string BinA, string ZoneB, string BinB, string AccountHint)[] WarehouseSpecs =
    [
        ("North Distribution Center", Guid.Parse("76c87ee3-24a9-437b-9160-b302b0125a57"), "Packing", "N-01", "Bulk Storage", "N-02", "gopesh.warehouse"),
        ("East Distribution Hub", Guid.Parse("0eafc419-bc8d-4fd2-9d0d-f10cd2653a54"), "Packing", "E-01", "Cold Storage", "E-02", "demo.warehouse"),
        ("South Fulfillment Center", Guid.Parse("21683c3d-b790-4f36-bcde-bac104a8ec30"), "Dispatch", "S-01", "Receiving", "S-02", "")
    ];

    private static readonly ProductInput[] ShowcaseProducts =
    [
        new("TAPE-48MM", "Clear packing tape (48 mm)", "Packaging", "roll", 3.40m),
        new("BOX-305", "Shipping carton (305 mm)", "Packaging", "each", 2.75m),
        new("PAPER-A4", "A4 copy paper (500 sheets)", "Office supplies", "ream", 6.50m),
        new("MAILER-MED", "Padded mailer (medium)", "Packaging", "each", 1.50m),
        new("LABEL-100", "Thermal shipping labels (100 pack)", "Office supplies", "pack", 4.85m),
        new("WRAP-300MM", "Stretch wrap film (300 mm)", "Packaging", "roll", 9.25m),
        new("BUBBLE-50M", "Bubble wrap roll (50 m)", "Packaging", "roll", 14.90m),
        new("PEN-BLUE-12", "Ballpoint pens blue (12 pack)", "Office supplies", "pack", 3.95m),
        new("GLOVES-NIT-L", "Nitrile work gloves (Large, box)", "Safety", "box", 11.40m),
        new("CUTTER-SAFE", "Retractable safety box cutter", "Hardware", "each", 5.60m),
        new("SCANNER-QR", "Handheld wireless QR scanner", "Electronics", "each", 68.00m),
        new("PRINTER-LBL", "Desktop thermal label printer", "Electronics", "each", 142.00m)
    ];

    private static readonly (string Name, string Contact, string Email, int LeadDays)[] SupplierSpecs =
    [
        ("Harbor Packaging Co.", "Ananya Rao", "orders@harbor-pack.example.test", 5),
        ("Summit Office Supply", "Rohan Mehta", "sales@summit-office.example.test", 7),
        ("Apex Safety Gear", "Priya Nair", "desk@apex-safety.example.test", 4),
        ("Metro Hardware Works", "Vikram Singh", "supply@metro-hw.example.test", 6),
        ("Orbit Tech Peripherals", "Karan Patel", "fulfillment@orbit-tech.example.test", 10)
    ];

    private static readonly (string Name, string Email, decimal CreditLimit)[] CustomerSpecs =
    [
        ("Lakeside Retail", "buying@lakeside.example.test", 15_000m),
        ("Orchard Stores", "orders@orchard.example.test", 12_000m),
        ("Skyline Logistics", "procurement@skyline.example.test", 25_000m),
        ("Greenfield Mart", "purchasing@greenfield.example.test", 8_500m),
        ("Beacon Electronics", "supply@beacon-elec.example.test", 20_000m),
        ("Cornerstone Supply", "accounts@cornerstone.example.test", 6_000m)
    ];

    private static async Task<DemoLocation[]> SeedLocationsAsync(
        IServiceProvider services, InventoryContext inventory, UserManager<Account> users)
    {
        var administration = services.GetRequiredService<IAdministrationService>();
        var accountWarehouses = await users.Users.AsNoTracking()
            .Where(user => user.WarehouseId != null && user.UserName != null)
            .Select(user => new { user.UserName, WarehouseId = user.WarehouseId!.Value })
            .ToDictionaryAsync(item => item.UserName!, item => item.WarehouseId);

        var result = new List<DemoLocation>();
        foreach (var spec in WarehouseSpecs)
        {
            var warehouseId = spec.AccountHint.Length > 0 && accountWarehouses.TryGetValue(spec.AccountHint, out var linked)
                ? linked
                : spec.FallbackId;

            if (!await inventory.Sites.AsNoTracking().AnyAsync(site => site.Id == warehouseId))
            {
                inventory.Sites.Add(new Site
                {
                    Id = warehouseId,
                    Name = spec.Name,
                    Kind = "Warehouse",
                    ParentId = null,
                    WarehouseId = warehouseId
                });
                await inventory.SaveChangesAsync();
            }

            var zoneA = await SiteAsync(spec.ZoneA, warehouseId);
            var binA = await SiteAsync(spec.BinA, zoneA);
            var zoneB = await SiteAsync(spec.ZoneB, warehouseId);
            var binB = await SiteAsync(spec.BinB, zoneB);
            result.Add(new DemoLocation(warehouseId, binA, binB));
        }

        return result.ToArray();

        async Task<Guid> SiteAsync(string name, Guid parent)
        {
            var existing = await inventory.Sites.AsNoTracking()
                .Where(site => site.Name == name && site.ParentId == parent)
                .Select(site => (Guid?)site.Id)
                .SingleOrDefaultAsync();
            return existing ?? Require(await administration.Create(new SiteInput(name, parent)));
        }
    }

    private static async Task<DemoCatalog> SeedCatalogAsync(
        IServiceProvider services, InventoryContext inventory, DemoLocation[] locations)
    {
        var catalog = services.GetRequiredService<ICatalogService>();
        var stock = services.GetRequiredService<IInventoryService>();
        var suppliers = services.GetRequiredService<ISupplierService>();
        var operations = services.GetRequiredService<IOperationsService>();
        var today = DateOnly.FromDateTime(services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime);

        var supplierIds = new List<Guid>();
        foreach (var spec in SupplierSpecs)
        {
            var existing = await inventory.Suppliers.AsNoTracking()
                .Where(row => row.Name == spec.Name)
                .Select(row => (Guid?)row.Id)
                .SingleOrDefaultAsync();
            supplierIds.Add(existing ?? await suppliers.Save(
                new SupplierInput(spec.Name, spec.Contact, spec.Email, spec.LeadDays), null));
        }

        var customerIds = new List<Guid>();
        foreach (var spec in CustomerSpecs)
        {
            var existing = await inventory.Customers.AsNoTracking()
                .Where(row => row.Name == spec.Name)
                .Select(row => (Guid?)row.Id)
                .SingleOrDefaultAsync();
            customerIds.Add(existing ?? Require(await operations.CreateCustomer(
                new CustomerInput(spec.Name, spec.Email, spec.CreditLimit))));
        }

        var productIds = new List<Guid>();
        for (var index = 0; index < ShowcaseProducts.Length; index++)
        {
            var input = ShowcaseProducts[index];
            var product = await inventory.Products.AsNoTracking()
                .Where(row => row.Sku == input.Sku)
                .Select(row => (Guid?)row.Id)
                .SingleOrDefaultAsync()
                ?? await catalog.Save(input, null);
            productIds.Add(product);

            var supplier = supplierIds[index % supplierIds.Count];
            if (!await inventory.SupplierPrices.AsNoTracking().AnyAsync(row =>
                row.ProductId == product && row.SupplierId == supplier))
            {
                await suppliers.AddPrice(supplier,
                    new SupplierPriceInput(product, decimal.Round(input.Price * 0.68m, 2), today.AddDays(-30), null));
            }

            for (var siteIdx = 0; siteIdx < locations.Length; siteIdx++)
            {
                var location = locations[siteIdx];
                if (!await inventory.StockLimits.AsNoTracking().AnyAsync(row =>
                    row.ProductId == product && row.WarehouseId == location.Warehouse))
                {
                    await catalog.Limits(new Thresholds(product, location.Warehouse, 10, 25, 400));
                }

                var bin = index % 2 == 0 ? location.Location : location.SecondaryLocation;
                var reference = Reference($"opening/{bin}/{input.Sku}");
                if (!await inventory.Movements.AsNoTracking().AnyAsync(row => row.Reference == reference))
                {
                    var isLowStock = (index == 0 && siteIdx == 0) || (index == 4 && siteIdx == 1) || (index == 10 && siteIdx == 2);
                    var quantity = isLowStock ? 8 : 80 + ((index * 13 + siteIdx * 17) % 120);
                    await stock.Post("opening", new StockWrite(product, bin, quantity, reference));
                }
            }
        }

        return new(productIds.ToArray(), supplierIds.ToArray(), customerIds.ToArray());
    }
}
