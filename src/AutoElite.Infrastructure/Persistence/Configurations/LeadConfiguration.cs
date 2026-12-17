using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Lead"/> with its notes and status history, which are loaded and saved with the lead.</summary>
internal sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    /// <summary>The foreign key of the children to the lead.</summary>
    public const string LeadKey = "LeadId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Lead> builder)
    {
        builder.ConfigureAggregateRoot("leads");

        builder.Property(lead => lead.ContactName).HasMaxLength(Lead.MaxContactNameLength);
        builder.Property(lead => lead.Comment).HasMaxLength(Lead.MaxCommentLength);
        builder.Property(lead => lead.LostComment).HasMaxLength(Lead.MaxLostCommentLength);
        builder.HasOne<ListItem>().WithMany().HasForeignKey(lead => lead.SourceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ListItem>().WithMany().HasForeignKey(lead => lead.LostReasonId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>().WithMany().HasForeignKey(lead => lead.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(lead => lead.ManagerId).OnDelete(DeleteBehavior.Restrict);
        builder.ComplexProperty(lead => lead.Consent, consent => consent.MapConsent());
        builder.ComplexProperty(lead => lead.Attribution, attribution =>
        {
            // Every tag is optional, so the attribution is one JSON column: null when there is none. The value object
            // cuts the tags to length itself.
            attribution.ToJson();
            attribution.Property(value => value.Source);
            attribution.Property(value => value.Medium);
            attribution.Property(value => value.Campaign);
            attribution.Property(value => value.LandingPage);
        });
        builder.Property(lead => lead.NextContactNote).HasMaxLength(Lead.MaxNextContactNoteLength);
        builder.HasOne<User>().WithMany().HasForeignKey(lead => lead.NextContactSetByUserId).OnDelete(DeleteBehavior.Restrict);

        // The list of contacts to make today and the reminder job look leads up by the time of the next contact.
        builder.HasIndex(lead => lead.NextContactAtUtc).HasFilter("next_contact_at_utc IS NOT NULL");
        builder.HasIndex(lead => new { lead.Status, lead.CreatedAtUtc });
        builder.HasIndex(lead => lead.CreatedAtUtc);

        builder.HasMany(lead => lead.Notes).WithOne().HasForeignKey(LeadKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(lead => lead.Notes).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(lead => lead.StatusHistory).WithOne().HasForeignKey(LeadKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(lead => lead.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(lead => lead.Activities).WithOne().HasForeignKey(LeadKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(lead => lead.Activities).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

/// <summary>Maps <see cref="LeadNote"/>, a note of a lead's journal.</summary>
internal sealed class LeadNoteConfiguration : IEntityTypeConfiguration<LeadNote>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LeadNote> builder)
    {
        builder.ConfigureChild("lead_notes", LeadConfiguration.LeadKey);
        builder.Property(note => note.Text).HasMaxLength(LeadNote.MaxTextLength);
        builder.HasOne<User>().WithMany().HasForeignKey(note => note.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="LeadStatusChange"/>, a transition of a lead's funnel.</summary>
internal sealed class LeadStatusChangeConfiguration : IEntityTypeConfiguration<LeadStatusChange>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LeadStatusChange> builder)
    {
        builder.ConfigureChild("lead_status_changes", LeadConfiguration.LeadKey);
        builder.Property(change => change.Reason).HasMaxLength(Lead.MaxLostCommentLength);
        builder.HasOne<User>().WithMany().HasForeignKey(change => change.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Maps <see cref="LeadActivity"/>, an assignment or a next contact in a lead's journal.</summary>
internal sealed class LeadActivityConfiguration : IEntityTypeConfiguration<LeadActivity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LeadActivity> builder)
    {
        builder.ConfigureChild("lead_activities", LeadConfiguration.LeadKey);
        builder.Property(activity => activity.Text).HasMaxLength(Lead.MaxNextContactNoteLength);
        builder.HasOne<User>().WithMany().HasForeignKey(activity => activity.ByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(activity => activity.ManagerId).OnDelete(DeleteBehavior.Restrict);

        // The queue gives a lead to the manager whose last lead from it came the longest ago.
        builder.HasIndex(activity => new { activity.ManagerId, activity.Kind, activity.OccurredAtUtc });
    }
}
