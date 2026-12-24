using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="PracticeProfile"/>; a contract has at most one profile.</summary>
internal sealed class PracticeProfileConfiguration : IEntityTypeConfiguration<PracticeProfile>
{
    /// <summary>The name of the shadow foreign key from a change of the instructor to its profile.</summary>
    public const string ProfileKey = "PracticeProfileId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PracticeProfile> builder)
    {
        builder.ConfigureAggregateRoot("practice_profiles");

        builder.PrimitiveCollection(profile => profile.OpenSkillIds)
            .HasField("_openSkillIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<Contract>().WithMany().HasForeignKey(profile => profile.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(profile => profile.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(profile => profile.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(profile => profile.ContractId).IsUnique();

        builder.HasMany(profile => profile.InstructorChanges).WithOne().HasForeignKey(ProfileKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(profile => profile.InstructorChanges).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="InstructorChange"/>.</summary>
internal sealed class InstructorChangeConfiguration : IEntityTypeConfiguration<InstructorChange>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InstructorChange> builder)
    {
        builder.ConfigureChild("instructor_changes", PracticeProfileConfiguration.ProfileKey);

        builder.Property(change => change.Reason).HasMaxLength(PracticeProfile.MaxReasonLength);
        builder.HasOne<User>().WithMany().HasForeignKey(change => change.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(change => change.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="TypicalWeek"/>; an instructor has at most one, and its windows are one JSON value.</summary>
internal sealed class TypicalWeekConfiguration : IEntityTypeConfiguration<TypicalWeek>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TypicalWeek> builder)
    {
        builder.ConfigureAggregateRoot("typical_weeks");

        builder.Ignore(week => week.Windows);
        builder.Ignore(week => week.Place);
        builder.ComplexCollection<List<WeeklyWindow>, WeeklyWindow>("_windows", windows => windows.ToJson("windows"));
        builder.Property(week => week.PlaceText).HasMaxLength(LessonPlace.MaxTextLength);
        builder.HasOne<User>().WithMany().HasForeignKey(week => week.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(week => week.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Place>().WithMany().HasForeignKey(week => week.PlaceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(week => week.InstructorId).IsUnique();
    }
}

/// <summary>
/// Maps <see cref="WaitingListEntry"/>. A contract has at most one open entry, and a window is offered to at most one
/// student at a time.
/// </summary>
internal sealed class WaitingListEntryConfiguration : IEntityTypeConfiguration<WaitingListEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WaitingListEntry> builder)
    {
        builder.ConfigureAggregateRoot("waiting_list_entries");

        builder.Ignore(entry => entry.Days);
        builder.PrimitiveCollection(entry => entry.PassedSlotIds)
            .HasField("_passedSlotIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<Contract>().WithMany().HasForeignKey(entry => entry.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(entry => entry.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DrivingSlot>().WithMany().HasForeignKey(entry => entry.OfferedSlotId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => entry.ContractId).IsUnique().HasFilter("status = 'Waiting'");
        builder.HasIndex(entry => entry.OfferedSlotId).IsUnique().HasFilter("offered_slot_id IS NOT NULL");
        builder.HasIndex(entry => new { entry.Status, entry.JoinedAtUtc });
    }
}
