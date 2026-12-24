using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="SchoolSettings"/>. The school has one settings record: every row has the shadow column
/// <see cref="Singleton"/> set to true, and a unique index on it rejects a second row, so two requests that create
/// the missing record at the same time cannot both succeed.
/// </summary>
internal sealed class SchoolSettingsConfiguration : IEntityTypeConfiguration<SchoolSettings>
{
    /// <summary>The name of the shadow property that makes the record single.</summary>
    public const string Singleton = "Singleton";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SchoolSettings> builder)
    {
        builder.ConfigureAggregateRoot("school_settings");

        builder.Property<bool>(Singleton).ValueGeneratedNever();
        builder.HasIndex(Singleton).IsUnique();
        builder.ToTable("school_settings", table => table.HasCheckConstraint("ck_school_settings_singleton", "singleton"));

        builder.Property(settings => settings.Name).HasMaxLength(SchoolSettings.MaxNameLength);
        builder.Property(settings => settings.Description).HasMaxLength(SchoolSettings.MaxDescriptionLength);
        builder.Property(settings => settings.TimeZoneId).HasMaxLength(EntityTypeBuilderExtensions.TimeZoneIdMaxLength);
        builder.PrimitiveCollection(settings => settings.LessonReminderLeadTimes)
            .HasField("_lessonReminderLeadTimes")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(settings => settings.FleetRules);
        builder.PrimitiveCollection(settings => settings.PaperReminderDays)
            .HasField("_paperReminderDays")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(settings => settings.StaffRules);
        builder.PrimitiveCollection(settings => settings.StaffPaperReminderDays)
            .HasField("_staffPaperReminderDays")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.PrimitiveCollection(settings => settings.RolesWithPapers)
            .HasField("_rolesWithPapers")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .ElementType(element => element.HasConversion<string>());

        // Stored by name, as every enumeration is, so that the stored values read the same after the enumeration grows.
        builder.PrimitiveCollection(settings => settings.AcceptedPaymentMethods)
            .HasField("_acceptedPaymentMethods")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .ElementType(element => element.HasConversion<string>());
        builder.PrimitiveCollection(settings => settings.TwoFactorRoles)
            .HasField("_twoFactorRoles")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .ElementType(element => element.HasConversion<string>());
        builder.OwnsMany(settings => settings.LeadLimitExceptions, exceptions =>
        {
            exceptions.ToJson();
            exceptions.Property(exception => exception.ManagerId);
            exceptions.Property(exception => exception.Limit);
        });
        builder.Navigation(settings => settings.LeadLimitExceptions).UsePropertyAccessMode(PropertyAccessMode.Field);

        // The rules are read as records made of the stored columns.
        builder.Ignore(settings => settings.AdmissionRules);
        builder.Ignore(settings => settings.StateExamRules);
        builder.Ignore(settings => settings.TheoryRules);
        builder.Ignore(settings => settings.PracticeRules);
        builder.HasOne<AdditionalService>().WithMany().HasForeignKey(settings => settings.ExamRetakeServiceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AdditionalService>().WithMany()
            .HasForeignKey(settings => settings.MissedLessonServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
