using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> builder)
    {
        builder.HasIndex(request => new { request.Status, request.CreatedAt });
        builder.HasIndex(request => new { request.RuleKind, request.ReferenceId });
        builder.Property(request => request.Value).HasPrecision(18, 2);
        builder.Property(request => request.Threshold).HasPrecision(18, 2);
        builder.Property(request => request.RuleKind).HasConversion<string>().HasMaxLength(64);
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(32);
    }
}
