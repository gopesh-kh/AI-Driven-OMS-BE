using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class AuditHistoryConfiguration : IEntityTypeConfiguration<AuditHistory>
{
    public void Configure(EntityTypeBuilder<AuditHistory> builder)
    {
        builder.HasIndex(entry => new { entry.RecordId, entry.At });
    }
}
