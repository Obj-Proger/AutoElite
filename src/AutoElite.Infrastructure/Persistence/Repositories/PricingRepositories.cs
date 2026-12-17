using AutoElite.Application.Pricing;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds discounts of the catalog.</summary>
internal sealed class DiscountRepository(AutoEliteDbContext dbContext) : Repository<Discount>(dbContext), IDiscountRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Discount>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Aggregates.OrderBy(discount => discount.Name).ToListAsync(cancellationToken);
}

/// <summary>Loads and adds additional services of the catalog.</summary>
internal sealed class AdditionalServiceRepository(AutoEliteDbContext dbContext)
    : Repository<AdditionalService>(dbContext), IAdditionalServiceRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<AdditionalService>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Aggregates.OrderBy(service => service.Name).ToListAsync(cancellationToken);
}

/// <summary>Loads and adds payment schedule templates.</summary>
internal sealed class ScheduleTemplateRepository(AutoEliteDbContext dbContext)
    : Repository<PaymentScheduleTemplate>(dbContext), IScheduleTemplateRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<PaymentScheduleTemplate>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await Aggregates.OrderBy(template => template.SortOrder).ThenBy(template => template.CustomName).ToListAsync(cancellationToken);
}
