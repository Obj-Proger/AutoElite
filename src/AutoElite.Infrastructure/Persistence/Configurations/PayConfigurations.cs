using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="PayRate"/>.</summary>
internal sealed class PayRateConfiguration : IEntityTypeConfiguration<PayRate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayRate> builder)
    {
        builder.ConfigureAggregateRoot("pay_rates");

        foreach (var amount in new[] { nameof(PayRate.DrivingHour), nameof(PayRate.TheoryHour), nameof(PayRate.ExamHour), nameof(PayRate.MonthlySalary) })
        {
            builder.Property<decimal?>(amount)
                .HasPrecision(EntityTypeBuilderExtensions.MoneyPrecision, EntityTypeBuilderExtensions.MoneyScale);
        }

        builder.HasOne<User>().WithMany().HasForeignKey(rate => rate.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(rate => new { rate.UserId, rate.StartsOn }).IsUnique();
    }
}

/// <summary>Maps <see cref="PayAdjustment"/>.</summary>
internal sealed class PayAdjustmentConfiguration : IEntityTypeConfiguration<PayAdjustment>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayAdjustment> builder)
    {
        builder.ConfigureAggregateRoot("pay_adjustments");

        builder.Property(adjustment => adjustment.Amount)
            .HasPrecision(EntityTypeBuilderExtensions.MoneyPrecision, EntityTypeBuilderExtensions.MoneyScale);
        builder.Property(adjustment => adjustment.Reason).HasMaxLength(PayAdjustment.MaxReasonLength);
        builder.HasOne<User>().WithMany().HasForeignKey(adjustment => adjustment.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(adjustment => adjustment.EnteredByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(adjustment => adjustment.Month);
    }
}

/// <summary>Maps <see cref="PayPeriod"/>.</summary>
internal sealed class PayPeriodConfiguration : IEntityTypeConfiguration<PayPeriod>
{
    internal const string PeriodKey = "PayPeriodId";

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayPeriod> builder)
    {
        builder.ConfigureAggregateRoot("pay_periods");

        builder.Property(period => period.Currency).HasMaxLength(Currency.CodeLength);
        builder.HasOne<User>().WithMany().HasForeignKey(period => period.ClosedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(period => period.Statements).WithOne().HasForeignKey(PeriodKey).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(period => period.Statements).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();
        builder.HasIndex(period => period.Month).IsUnique();
    }
}

/// <summary>Maps <see cref="PayStatement"/>; its lines never change, so they are kept as a document.</summary>
internal sealed class PayStatementConfiguration : IEntityTypeConfiguration<PayStatement>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PayStatement> builder)
    {
        builder.ConfigureChild("pay_statements", PayPeriodConfiguration.PeriodKey);

        builder.OwnsMany(statement => statement.Lines, lines => lines.ToJson());
        builder.Navigation(statement => statement.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<User>().WithMany().HasForeignKey(statement => statement.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
