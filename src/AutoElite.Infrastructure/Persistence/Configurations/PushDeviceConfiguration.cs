using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="PushDevice"/>: the installation identifier is unique, since a device is one installation, and the
/// devices of a user are found by the index on the user. The name of the foreign key is given, so that it does not depend on the order in
/// which the configurations name the tables; a user's devices go with the user.
/// </summary>
internal sealed class PushDeviceConfiguration : IEntityTypeConfiguration<PushDevice>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        builder.ConfigureAggregateRoot("push_devices");

        builder.Property(device => device.InstallationId).HasMaxLength(PushDevice.MaxInstallationIdLength);
        builder.HasIndex(device => device.InstallationId).IsUnique();
        builder.HasOne<User>().WithMany()
            .HasForeignKey(device => device.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_push_devices_users_user_id");
    }
}
