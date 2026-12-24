using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="StaffPaper"/>.</summary>
internal sealed class StaffPaperConfiguration : IEntityTypeConfiguration<StaffPaper>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StaffPaper> builder)
    {
        builder.ConfigureAggregateRoot("staff_papers");

        builder.Property(paper => paper.Number).HasMaxLength(TermPaper.MaxNumberLength);
        builder.Property(paper => paper.Note).HasMaxLength(TermPaper.MaxNoteLength);
        builder.HasOne<User>().WithMany().HasForeignKey(paper => paper.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ListItem>().WithMany().HasForeignKey(paper => paper.KindId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(paper => new { paper.UserId, paper.KindId });
        builder.HasIndex(paper => paper.ValidUntil);
    }
}

/// <summary>Maps <see cref="StaffAbsence"/>.</summary>
internal sealed class StaffAbsenceConfiguration : IEntityTypeConfiguration<StaffAbsence>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<StaffAbsence> builder)
    {
        builder.ConfigureAggregateRoot("staff_absences");

        builder.Property(absence => absence.Comment).HasMaxLength(StaffAbsence.MaxCommentLength);
        builder.Property(absence => absence.DecisionNote).HasMaxLength(StaffAbsence.MaxCommentLength);
        builder.HasOne<User>().WithMany().HasForeignKey(absence => absence.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(absence => absence.StandInId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(absence => absence.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(absence => absence.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(absence => new { absence.UserId, absence.Until });
        builder.HasIndex(absence => absence.Status);
    }
}
