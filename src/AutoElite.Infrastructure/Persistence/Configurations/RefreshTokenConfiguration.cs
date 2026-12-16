using AutoElite.Application.Users.Sessions;
using AutoElite.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="RefreshToken"/>; tokens are found by their unique hash, and the sessions of a user by the user.</summary>
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(token => token.Id);
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.HasRowVersion();
        builder.Property(token => token.TokenHash).HasMaxLength(RefreshToken.HashLength).IsFixedLength();
        builder.HasIndex(token => token.TokenHash).IsUnique();
        builder.Property(token => token.DeviceName).HasMaxLength(DeviceNames.MaxLength);
        builder.Property(token => token.Address).HasMaxLength(RefreshToken.MaxAddressLength);
        builder.HasIndex(token => token.UserId);
        builder.HasIndex(token => token.SessionId);
        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
