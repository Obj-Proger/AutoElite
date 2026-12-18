using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="User"/>; the email address, stored in lower case, is unique.</summary>
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ConfigureAggregateRoot("users");

        builder.ComplexProperty(user => user.FullName, name =>
        {
            name.Property(value => value.LastName).HasMaxLength(FullName.MaxNamePartLength);
            name.Property(value => value.FirstName).HasMaxLength(FullName.MaxNamePartLength);
            name.Property(value => value.MiddleName).HasMaxLength(FullName.MaxNamePartLength);
        });
        builder.ComplexProperty(user => user.Consent, consent => consent.MapConsent());

        // The medical certificate is a few columns, null when there is none; its scan is one of the student's documents.
        builder.ComplexProperty(user => user.MedicalCertificate, certificate =>
        {
            certificate.MapReadOnlyProperties();
            certificate.Property(value => value.Number).HasMaxLength(MedicalCertificate.MaxNumberLength);
            certificate.Property(value => value.Categories).HasMaxLength(MedicalCertificate.MaxCategoriesLength);
        });
        builder.HasIndex(user => user.Email).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(user => user.BranchId).OnDelete(DeleteBehavior.Restrict);

        // The other branches of the work zone, as an array; a branch is deactivated rather than deleted.
        builder.PrimitiveCollection(user => user.ZoneBranchIds)
            .HasField("_zoneBranchIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // Removing the photo empties the reference; the domain handler of the deletion then finds nothing to change.
        builder.HasOne<Document>().WithMany().HasForeignKey(user => user.PhotoDocumentId).OnDelete(DeleteBehavior.SetNull);
    }
}
