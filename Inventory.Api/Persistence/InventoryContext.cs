using System.Linq.Expressions;
using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api;

/// <summary>Transactional inventory store with filtered business records.</summary>
public sealed class InventoryContext(DbContextOptions<InventoryContext> options) : DbContext(options)
{
    internal DbSet<Site> Sites => Set<Site>();
    internal DbSet<AuditHistory> History => Set<AuditHistory>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryContext).Assembly);
        ApplySoftDeleteFilters(modelBuilder);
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
