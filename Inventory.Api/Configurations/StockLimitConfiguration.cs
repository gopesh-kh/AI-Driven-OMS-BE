using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class StockLimitConfiguration : IEntityTypeConfiguration<StockLimit>
{
    public void Configure(EntityTypeBuilder<StockLimit> builder)
    {
        builder.HasIndex(limit => new { limit.ProductId, limit.WarehouseId }).IsUnique();
    }
}
