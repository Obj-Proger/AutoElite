using AutoElite.Application.Users.Sessions;
using AutoElite.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="SignInChallenge"/>; challenges are found by their unique hash.</summary>
internal sealed class SignInChallengeConfiguration : IEntityTypeConfiguration<SignInChallenge>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SignInChallenge> builder)
    {
        builder.ToTable("sign_in_challenges");
        builder.HasKey(challenge => challenge.Id);
        builder.Property(challenge => challenge.Id).ValueGeneratedNever();
        builder.Property(challenge => challenge.TokenHash).HasMaxLength(SecretTokens.HashLength).IsFixedLength();
        builder.HasIndex(challenge => challenge.TokenHash).IsUnique();
        builder.HasIndex(challenge => challenge.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(challenge => challenge.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="TrustedDevice"/>; devices are found by their unique hash.</summary>
internal sealed class TrustedDeviceConfiguration : IEntityTypeConfiguration<TrustedDevice>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TrustedDevice> builder)
    {
        builder.ToTable("trusted_devices");
        builder.HasKey(device => device.Id);
        builder.Property(device => device.Id).ValueGeneratedNever();
        builder.Property(device => device.TokenHash).HasMaxLength(SecretTokens.HashLength).IsFixedLength();
        builder.Property(device => device.DeviceName).HasMaxLength(DeviceNames.MaxLength);
        builder.HasIndex(device => device.TokenHash).IsUnique();
        builder.HasIndex(device => device.UserId);
        builder.HasOne<User>().WithMany().HasForeignKey(device => device.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
