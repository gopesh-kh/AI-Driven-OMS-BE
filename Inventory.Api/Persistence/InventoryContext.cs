using System.Linq.Expressions;
using Inventory.Api.Persistence;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api;

/// <summary>Transactional inventory store with filtered business records.</summary>
public sealed class InventoryContext(DbContextOptions<InventoryContext> options) : IdentityDbContext<Account>(options)
{
    internal DbSet<IdentityEvent> IdentityHistory => Set<IdentityEvent>();
    internal DbSet<Site> Sites => Set<Site>();
    internal DbSet<AuditHistory> History => Set<AuditHistory>();
    internal DbSet<Product> Products => Set<Product>();
    internal DbSet<StockLimit> StockLimits => Set<StockLimit>();
    internal DbSet<Balance> Balances => Set<Balance>();
    internal DbSet<Movement> Movements => Set<Movement>();
    internal DbSet<RuleDefinition> RuleDefinitions => Set<RuleDefinition>();
    internal DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
    internal DbSet<Supplier> Suppliers => Set<Supplier>();
    internal DbSet<SupplierPrice> SupplierPrices => Set<SupplierPrice>();
    internal DbSet<SupplierDeliveryMetric> SupplierDeliveryMetrics => Set<SupplierDeliveryMetric>();
    internal DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    internal DbSet<TransferOrder> TransferOrders => Set<TransferOrder>();
    internal DbSet<Customer> Customers => Set<Customer>();
    internal DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    internal DbSet<CycleCount> CycleCounts => Set<CycleCount>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Account>().HasIndex(account => account.RefreshDigest).IsUnique();
        builder.Entity<IdentityEvent>().ToTable("IdentityHistory");

        builder.ApplyConfigurationsFromAssembly(typeof(InventoryContext).Assembly);
        ApplySoftDeleteFilters(builder);
    }

    private static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
    {
        var recordTypes = modelBuilder.Model
            .GetEntityTypes()
            .Where(entity => typeof(Record).IsAssignableFrom(entity.ClrType))
            .ToList();

        foreach (var entityType in recordTypes)
        {
            var parameter = Expression.Parameter(entityType.ClrType, "record");
            var isDeletedProperty = Expression.Property(parameter, nameof(Record.IsDeleted));
            var filter = Expression.Lambda(Expression.Not(isDeletedProperty), parameter);
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
        }
    }
}
