using Inventory.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Api.Configurations;

internal sealed class RuleDefinitionConfiguration : IEntityTypeConfiguration<RuleDefinition>
{
    public void Configure(EntityTypeBuilder<RuleDefinition> builder)
    {
        builder.HasIndex(rule => new { rule.Kind, rule.RuleVersion }).IsUnique();
        builder.Property(rule => rule.Threshold).HasPrecision(18, 2);
        builder.Property(rule => rule.Kind).HasConversion<string>().HasMaxLength(64);
    }
}
