using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="PrivacyPolicy"/>, a published version of the privacy policy. The number of a version is unique, so
/// that two administrators publishing at the same time cannot both get the same one.
/// </summary>
internal sealed class PrivacyPolicyConfiguration : IEntityTypeConfiguration<PrivacyPolicy>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PrivacyPolicy> builder)
    {
        builder.ConfigureAggregateRoot("privacy_policies");

        builder.Property(policy => policy.Text).HasMaxLength(PrivacyPolicy.MaxTextLength);
        builder.HasIndex(policy => policy.Version).IsUnique();
    }
}
