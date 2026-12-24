using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
namespace Inventory.Api;

/// <summary>Transactional inventory store with filtered business records.</summary>
public sealed class InventoryContext(DbContextOptions<InventoryContext> options) : DbContext(options)
{
    internal DbSet<Site> Sites => Set<Site>();
    internal DbSet<AuditHistory> History => Set<AuditHistory>();
    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AuditHistory>().HasIndex(entry => new { entry.RecordId, entry.At });
        model.Entity<Site>().HasIndex(site => new { site.ParentId, site.Name }).IsUnique().HasFilter("[IsDeleted] = 0");
        model.Entity<Site>().HasIndex(site => site.WarehouseId);
        model.Entity<Product>().HasIndex(product => product.Sku).IsUnique();
        model.Entity<Product>().Property(product => product.Price).HasPrecision(18, 2);
        model.Entity<StockLimit>().HasIndex(limit => new { limit.ProductId, limit.WarehouseId }).IsUnique();
        model.Entity<Balance>().HasIndex(row => new { row.SiteId, row.ProductId }).IsUnique();
        model.Entity<Movement>().HasIndex(row => row.Reference).IsUnique();
        model.Entity<Movement>().HasIndex(row => new { row.WarehouseId, row.CreatedAt });
        foreach (var type in model.Model.GetEntityTypes().Where(entity => typeof(Record).IsAssignableFrom(entity.ClrType)).ToList())
        {
            var record = System.Linq.Expressions.Expression.Parameter(type.ClrType, "record");
            model.Entity(type.ClrType).HasQueryFilter(System.Linq.Expressions.Expression.Lambda(System.Linq.Expressions.Expression.Not(System.Linq.Expressions.Expression.Property(record, nameof(Record.IsDeleted))), record));
        }
    }
}
