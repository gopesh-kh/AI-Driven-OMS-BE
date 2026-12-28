using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class SupplierDeliveryMetricConfiguration : IEntityTypeConfiguration<SupplierDeliveryMetric>
{
    public void Configure(EntityTypeBuilder<SupplierDeliveryMetric> builder)
    {
        builder.HasIndex(metric => new { metric.SupplierId, metric.RecordedAt });
    }
}
