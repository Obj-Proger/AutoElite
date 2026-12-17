using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoElite.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Discount"/>, a discount of the school's catalog.</summary>
internal sealed class DiscountConfiguration : IEntityTypeConfiguration<Discount>
{
    /// <summary>The digits of a percentage, below 100 with two decimals.</summary>
    private const int PercentPrecision = 4;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Discount> builder)
    {
        builder.ConfigureAggregateRoot("discounts");

        builder.Property(discount => discount.Name).HasMaxLength(Discount.MaxNameLength);
        builder.Property(discount => discount.Description).HasMaxLength(Discount.MaxDescriptionLength);
        builder.Property(discount => discount.Percent).HasPrecision(PercentPrecision, 2);
        builder.ComplexProperty(discount => discount.Amount, amount => amount.MapMoney());
    }
}

/// <summary>Maps <see cref="AdditionalService"/>, a service of the school's catalog.</summary>
internal sealed class AdditionalServiceConfiguration : IEntityTypeConfiguration<AdditionalService>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AdditionalService> builder)
    {
        builder.ConfigureAggregateRoot("additional_services");

        builder.Property(service => service.Name).HasMaxLength(AdditionalService.MaxNameLength);
        builder.Property(service => service.Description).HasMaxLength(AdditionalService.MaxDescriptionLength);
        builder.ComplexProperty(service => service.Price, price => price.MapMoney());
    }
}

/// <summary>
/// Maps <see cref="PaymentScheduleTemplate"/>; the parts are one JSON column, and a built-in code is unique. The
/// built-in templates themselves are created by the migration that adds the table.
/// </summary>
internal sealed class PaymentScheduleTemplateConfiguration : IEntityTypeConfiguration<PaymentScheduleTemplate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PaymentScheduleTemplate> builder)
    {
        builder.ConfigureAggregateRoot("payment_schedule_templates");

        builder.Property(template => template.Code).HasMaxLength(ListItem.MaxCodeLength);
        builder.Property(template => template.CustomName).HasMaxLength(PaymentScheduleTemplate.MaxNameLength);
        builder.HasIndex(template => template.Code).IsUnique().HasFilter("code IS NOT NULL");
        builder.HasIndex(template => template.SortOrder);
        // The parts are read through the list the template keeps, since a complex collection needs a list it can fill.
        builder.Ignore(template => template.Parts);
        builder.ComplexCollection<List<SchedulePart>, SchedulePart>("_parts", parts =>
        {
            parts.ToJson("parts");
            parts.MapReadOnlyProperties();
        });
    }
}

/// <summary>
/// Maps <see cref="PaymentGatewaySettings"/>. Like the school settings, the record is single: every row has the shadow
/// column <see cref="SchoolSettingsConfiguration.Singleton"/> set to true under a unique index.
/// </summary>
internal sealed class PaymentGatewaySettingsConfiguration : IEntityTypeConfiguration<PaymentGatewaySettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PaymentGatewaySettings> builder)
    {
        builder.ConfigureAggregateRoot("payment_gateway_settings");

        builder.Property<bool>(SchoolSettingsConfiguration.Singleton).ValueGeneratedNever();
        builder.HasIndex(SchoolSettingsConfiguration.Singleton).IsUnique();
        builder.ToTable("payment_gateway_settings", table => table.HasCheckConstraint("ck_payment_gateway_settings_singleton", "singleton"));

        builder.Property(settings => settings.AccountId).HasMaxLength(PaymentGatewaySettings.MaxAccountIdLength);
        builder.Property(settings => settings.ProtectedSecretKey).HasMaxLength(PaymentGatewaySettings.MaxProtectedKeyLength);
        builder.Property(settings => settings.ProtectedWebhookSecret).HasMaxLength(PaymentGatewaySettings.MaxProtectedKeyLength);
        builder.Property(settings => settings.SecretKeyHint).HasMaxLength(PaymentGatewaySettings.MaxKeyHintLength);
        builder.Ignore(settings => settings.IsReady);
        builder.Ignore(settings => settings.SendsReceipts);
    }
}
