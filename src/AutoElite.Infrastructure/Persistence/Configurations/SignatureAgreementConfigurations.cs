using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="SignatureAgreement"/>, a published edition of the agreement on the electronic signature. The number of
/// an edition is unique, so that two administrators publishing at the same time cannot both get the same one.
/// </summary>
internal sealed class SignatureAgreementConfiguration : IEntityTypeConfiguration<SignatureAgreement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SignatureAgreement> builder)
    {
        builder.ConfigureAggregateRoot("signature_agreements");

        builder.Property(agreement => agreement.Text).HasMaxLength(SignatureAgreement.MaxTextLength);
        builder.HasIndex(agreement => agreement.Edition).IsUnique();
    }
}

/// <summary>
/// Maps <see cref="SignatureAgreementAcceptance"/>. A user accepts an edition once, which a unique index keeps even when
/// two devices accept at the same time.
/// </summary>
internal sealed class SignatureAgreementAcceptanceConfiguration : IEntityTypeConfiguration<SignatureAgreementAcceptance>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SignatureAgreementAcceptance> builder)
    {
        builder.ConfigureAggregateRoot("signature_agreement_acceptances");

        builder.Property(acceptance => acceptance.Address).HasMaxLength(SignatureAgreementAcceptance.MaxAddressLength);
        builder.Property(acceptance => acceptance.DeviceName).HasMaxLength(SignatureAgreementAcceptance.MaxDeviceNameLength);
        builder.HasIndex(acceptance => new { acceptance.UserId, acceptance.AgreementId }).IsUnique();
        builder.HasIndex(acceptance => acceptance.AgreementId);
        builder.HasOne<User>().WithMany().HasForeignKey(acceptance => acceptance.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SignatureAgreement>()
            .WithMany()
            .HasForeignKey(acceptance => acceptance.AgreementId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
