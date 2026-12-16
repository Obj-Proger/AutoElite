using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="RolePermission"/>; the school makes at most one choice per role and permission.</summary>
internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ConfigureAggregateRoot("role_permissions");

        builder.HasIndex(choice => new { choice.Role, choice.Permission }).IsUnique();
    }
}
