using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class SupplierPriceConfiguration : IEntityTypeConfiguration<SupplierPrice>
{
    public void Configure(EntityTypeBuilder<SupplierPrice> builder)
    {
        builder.HasIndex(price => new { price.SupplierId, price.ProductId, price.EffectiveFrom }).IsUnique();
        builder.Property(price => price.UnitPrice).HasPrecision(18, 2);
    }
}
