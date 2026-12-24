using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.HasIndex(site => new { site.ParentId, site.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
        builder.HasIndex(site => site.WarehouseId);
    }
}
