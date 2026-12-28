using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class TransferOrderConfiguration : IEntityTypeConfiguration<TransferOrder>
{
    public void Configure(EntityTypeBuilder<TransferOrder> builder)
    {
        builder.HasIndex(transfer => transfer.RequestReference).IsUnique();
        builder.HasIndex(transfer => new { transfer.SourceWarehouseId, transfer.Status });
        builder.Property(transfer => transfer.Status).HasConversion<string>().HasMaxLength(32);
    }
}
