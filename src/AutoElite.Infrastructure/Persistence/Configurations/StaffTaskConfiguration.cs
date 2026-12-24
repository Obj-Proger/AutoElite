using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="StaffTask"/>. The record a task is about is an optional complex property of two columns, indexed
/// by a script (<c>04-staff-task-subject</c>); the overdue check finds open tasks through a partial index, and a record has
/// at most one open task of the system.
/// </summary>
internal sealed class StaffTaskConfiguration : IEntityTypeConfiguration<StaffTask>
{
    /// <summary>The name of the shadow foreign key from a comment to its task.</summary>
    public const string TaskKey = "StaffTaskId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StaffTask> builder)
    {
        builder.ConfigureAggregateRoot("staff_tasks");

        builder.Property(task => task.Title).HasMaxLength(StaffTask.MaxTitleLength);
        builder.Property(task => task.Description).HasMaxLength(StaffTask.MaxDescriptionLength);
        builder.ComplexProperty(task => task.Subject, subject =>
        {
            subject.Property(reference => reference.Kind).HasColumnName("subject_kind");
            subject.Property(reference => reference.Id).HasColumnName("subject_id");
        });
        builder.PrimitiveCollection(task => task.WatcherIds)
            .HasField("_watcherIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<User>().WithMany().HasForeignKey(task => task.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(task => task.SetByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(task => new { task.AssigneeId, task.DueAtUtc });
        builder.HasIndex(task => task.DueAtUtc)
            .HasFilter("status <> 'Done'")
            .HasDatabaseName("ix_staff_tasks_due_at_utc_open");
        builder.HasIndex(task => task.SourceId)
            .IsUnique()
            .HasFilter("source_id is not null and status <> 'Done'")
            .HasDatabaseName("ix_staff_tasks_source_id_open");

        builder.HasMany(task => task.Comments).WithOne().HasForeignKey(TaskKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(task => task.Comments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="StaffTaskComment"/>.</summary>
internal sealed class StaffTaskCommentConfiguration : IEntityTypeConfiguration<StaffTaskComment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StaffTaskComment> builder)
    {
        builder.ConfigureChild("staff_task_comments", StaffTaskConfiguration.TaskKey);

        builder.Property(comment => comment.Text).HasMaxLength(StaffTaskComment.MaxTextLength);
        builder.HasOne<User>().WithMany().HasForeignKey(comment => comment.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
