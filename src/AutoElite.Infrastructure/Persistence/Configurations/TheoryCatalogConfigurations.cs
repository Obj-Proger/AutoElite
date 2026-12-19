using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Classroom"/>; the names of the classrooms of a branch differ.</summary>
internal sealed class ClassroomConfiguration : IEntityTypeConfiguration<Classroom>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Classroom> builder)
    {
        builder.ConfigureAggregateRoot("classrooms");

        builder.Property(classroom => classroom.Name).HasMaxLength(Classroom.MaxNameLength);
        builder.HasOne<Branch>().WithMany().HasForeignKey(classroom => classroom.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(classroom => new { classroom.BranchId, classroom.Name }).IsUnique();
    }
}

/// <summary>Maps <see cref="NonWorkingDay"/>, a day or a stretch of days the school rests.</summary>
internal sealed class NonWorkingDayConfiguration : IEntityTypeConfiguration<NonWorkingDay>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<NonWorkingDay> builder)
    {
        builder.ConfigureAggregateRoot("non_working_days");

        builder.Property(day => day.Name).HasMaxLength(NonWorkingDay.MaxNameLength);
        builder.HasIndex(day => day.StartDate);
    }
}

/// <summary>Maps <see cref="TopicMaterial"/>; the materials of a topic are read in the order of their positions.</summary>
internal sealed class TopicMaterialConfiguration : IEntityTypeConfiguration<TopicMaterial>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TopicMaterial> builder)
    {
        builder.ConfigureAggregateRoot("topic_materials");

        builder.Property(material => material.Title).HasMaxLength(TopicMaterial.MaxTitleLength);
        builder.Property(material => material.Url).HasMaxLength(TopicMaterial.MaxUrlLength);
        builder.Property(material => material.Body).HasMaxLength(TopicMaterial.MaxBodyLength);
        builder.HasOne<Course>().WithMany().HasForeignKey(material => material.CourseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<CourseTopic>().WithMany().HasForeignKey(material => material.TopicId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Document>().WithMany().HasForeignKey(material => material.DocumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(material => new { material.TopicId, material.Position });
        builder.HasIndex(material => material.CourseId);
    }
}

/// <summary>Maps <see cref="TopicCredit"/>; a contract has a topic counted another way at most once.</summary>
internal sealed class TopicCreditConfiguration : IEntityTypeConfiguration<TopicCredit>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TopicCredit> builder)
    {
        builder.ConfigureAggregateRoot("topic_credits");

        builder.Property(credit => credit.Comment).HasMaxLength(TopicCredit.MaxCommentLength);
        builder.HasOne<Contract>().WithMany().HasForeignKey(credit => credit.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(credit => credit.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CourseTopic>().WithMany().HasForeignKey(credit => credit.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(credit => credit.CreditedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TopicCheck>().WithMany().HasForeignKey(credit => credit.CheckId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(credit => new { credit.ContractId, credit.TopicId }).IsUnique();
    }
}

/// <summary>Maps <see cref="TopicCheck"/>, a self-study test on a topic, with the questions it drew.</summary>
internal sealed class TopicCheckConfiguration : IEntityTypeConfiguration<TopicCheck>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TopicCheck> builder)
    {
        builder.ConfigureAggregateRoot("topic_checks");

        builder.PrimitiveCollection(check => check.QuestionIds)
            .HasField("_questionIds")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<Contract>().WithMany().HasForeignKey(check => check.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(check => check.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CourseTopic>().WithMany().HasForeignKey(check => check.TopicId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(check => new { check.ContractId, check.TopicId });
    }
}
