using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class CycleCountConfiguration : IEntityTypeConfiguration<CycleCount>
{
    public void Configure(EntityTypeBuilder<CycleCount> builder)
    {
        builder.HasIndex(count => count.RequestReference).IsUnique();
        builder.HasIndex(count => new { count.WarehouseId, count.Status });
        builder.Property(count => count.Status).HasConversion<string>().HasMaxLength(32);
    }
}
