using Inventory.Api.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Repositories;

/// <summary>Offline, resumable backfill. Archived contacts need the same protection as active ones.</summary>
internal sealed class ContactMigration(InventoryContext database, ContactProtection protection)
{
    internal async Task RunAsync()
    {
        const int batchSize = 100;
        while (true)
        {
            var customers = await database.Customers.IgnoreQueryFilters().Where(row => row.ProtectedContact == null)
                .OrderBy(row => row.Id).Take(batchSize).ToListAsync();
            var suppliers = await database.Suppliers.IgnoreQueryFilters().Where(row => row.ProtectedContact == null)
                .OrderBy(row => row.Id).Take(batchSize).ToListAsync();
            if (customers.Count + suppliers.Count == 0) return;
            foreach (var customer in customers) protection.Set(customer, customer.Name, customer.Email);
            foreach (var supplier in suppliers) protection.Set(supplier, supplier.ContactName, supplier.ContactEmail);
            await database.SaveChangesAsync();
            database.ChangeTracker.Clear();
        }
    }
}
