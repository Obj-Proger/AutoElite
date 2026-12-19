using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="TheoryLesson"/> with its attendance marks, guests and the parts of topics it covers, kept as JSON. Overlapping lessons of a group or an instructor are
/// rejected by exclusion constraints (<see cref="DatabaseObjects"/>), which need the time as two plain columns.
/// </summary>
internal sealed class TheoryLessonConfiguration : IEntityTypeConfiguration<TheoryLesson>
{
    /// <summary>The foreign key of the marks to the lesson.</summary>
    public const string LessonKey = "TheoryLessonId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TheoryLesson> builder)
    {
        builder.ConfigureAggregateRoot("theory_lessons");

        builder.ComplexProperty(lesson => lesson.Time, time => time.MapTime());
        builder.Property(lesson => lesson.CancellationReason).HasMaxLength(TheoryLesson.MaxCancellationReasonLength);
        builder.HasOne<StudyGroup>().WithMany().HasForeignKey(lesson => lesson.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CourseTopic>().WithMany().HasForeignKey(lesson => lesson.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(lesson => lesson.InstructorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(lesson => lesson.Status);
        builder.Property(lesson => lesson.VideoLink).HasMaxLength(LessonSetting.MaxVideoLinkLength);
        builder.HasOne<Classroom>().WithMany().HasForeignKey(lesson => lesson.ClassroomId).OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(lesson => lesson.Setting);

        // The parts are read through the list the lesson keeps, since a complex collection needs a list it can fill.
        builder.Ignore(lesson => lesson.Parts);
        builder.ComplexCollection<List<LessonTopicPart>, LessonTopicPart>("_parts", parts => parts.ToJson("parts"));

        builder.HasMany(lesson => lesson.Guests).WithOne().HasForeignKey(LessonKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(lesson => lesson.Guests).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(lesson => lesson.Attendance).WithOne().HasForeignKey(LessonKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(lesson => lesson.Attendance).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="LessonAttendance"/>; a contract has at most one mark per lesson.</summary>
internal sealed class LessonAttendanceConfiguration : IEntityTypeConfiguration<LessonAttendance>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LessonAttendance> builder)
    {
        builder.ConfigureChild("lesson_attendance", TheoryLessonConfiguration.LessonKey);
        builder.Property(mark => mark.Comment).HasMaxLength(LessonAttendance.MaxCommentLength);
        builder.HasIndex(TheoryLessonConfiguration.LessonKey, nameof(LessonAttendance.ContractId)).IsUnique();
        builder.HasIndex(mark => mark.StudentId);
        builder.HasOne<Contract>().WithMany().HasForeignKey(mark => mark.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(mark => mark.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(mark => mark.MarkedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="LessonGuest"/>; a contract comes to a lesson as a guest at most once.</summary>
internal sealed class LessonGuestConfiguration : IEntityTypeConfiguration<LessonGuest>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LessonGuest> builder)
    {
        builder.ConfigureChild("lesson_guests", TheoryLessonConfiguration.LessonKey);
        builder.HasIndex(TheoryLessonConfiguration.LessonKey, nameof(LessonGuest.ContractId)).IsUnique();
        builder.HasIndex(guest => guest.ContractId);
        builder.HasOne<Contract>().WithMany().HasForeignKey(guest => guest.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(guest => guest.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(guest => guest.AddedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
