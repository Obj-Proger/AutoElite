using AutoElite.Application.Settings;

namespace AutoElite.Application.Pricing.GetPricingCatalogs;

/// <summary>Reads the catalogs; they are small, so they are read whole and filtered here.</summary>
internal sealed class GetPricingCatalogsQueryHandler(
    IDiscountRepository discountRepository,
    IAdditionalServiceRepository serviceRepository,
    IScheduleTemplateRepository templateRepository,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser) : IQueryHandler<GetPricingCatalogsQuery, PricingCatalogs>
{
    /// <inheritdoc />
    public async Task<Result<PricingCatalogs>> Handle(GetPricingCatalogsQuery query, CancellationToken cancellationToken)
    {
        var withHidden = query.IncludeHidden && currentUser.IsInRole(UserRole.Administrator);
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var discounts = await discountRepository.GetAllAsync(cancellationToken);
        var services = await serviceRepository.GetAllAsync(cancellationToken);
        var templates = await templateRepository.GetAllAsync(cancellationToken);

        return new PricingCatalogs(
            [.. discounts.Where(discount => withHidden || !discount.IsHidden).Select(DiscountDetails.From)],
            [.. services.Where(service => withHidden || !service.IsHidden).Select(AdditionalServiceDetails.From)],
            [.. templates
                .Where(template => withHidden || !template.IsHidden)
                .Select(template => ScheduleTemplateDetails.From(template, settings.DefaultScheduleTemplateId))],
            settings.DefaultScheduleTemplateId,
            settings.PaymentReminderDaysBefore,
            settings.RemindOnDueDate,
            settings.NotifyCuratorOfOverdue);
    }
}
