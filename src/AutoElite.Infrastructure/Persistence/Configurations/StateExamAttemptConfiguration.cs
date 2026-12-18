using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="StateExamAttempt"/>, an attempt at the exam in the traffic police, read by contract.</summary>
internal sealed class StateExamAttemptConfiguration : IEntityTypeConfiguration<StateExamAttempt>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StateExamAttempt> builder)
    {
        builder.ConfigureAggregateRoot("state_exam_attempts");

        builder.Property(attempt => attempt.Office).HasMaxLength(StateExamAttempt.MaxOfficeLength);
        builder.HasIndex(attempt => new { attempt.ContractId, attempt.TakenOn });
        builder.HasIndex(attempt => attempt.StudentId);
        builder.HasOne<Contract>().WithMany().HasForeignKey(attempt => attempt.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(attempt => attempt.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(attempt => attempt.RecordedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(attempt => attempt.ConfirmedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
