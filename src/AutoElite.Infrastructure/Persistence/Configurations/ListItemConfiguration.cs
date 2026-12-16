using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="ListItem"/>; the items of a list are read in their order, and a built-in code is unique within its
/// list. The built-in items themselves are created by the migration that adds the table.
/// </summary>
internal sealed class ListItemConfiguration : IEntityTypeConfiguration<ListItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ListItem> builder)
    {
        builder.ConfigureAggregateRoot("list_items");

        builder.Property(item => item.Code).HasMaxLength(ListItem.MaxCodeLength);
        builder.Property(item => item.CustomName).HasMaxLength(ListItem.MaxNameLength);
        builder.HasIndex(item => new { item.List, item.SortOrder });
        builder.HasIndex(item => new { item.List, item.Code }).IsUnique().HasFilter("code IS NOT NULL");
    }
}
