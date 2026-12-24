using AutoElite.Application.Pay;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads, adds and removes the rates of the staff.</summary>
internal sealed class PayRateRepository(AutoEliteDbContext dbContext) : Repository<PayRate>(dbContext), IPayRateRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<PayRate>> GetOfUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await Aggregates.Where(rate => rate.UserId == userId).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public void Remove(PayRate rate) => Aggregates.Remove(rate);
}

/// <summary>Loads, adds and removes the additions and deductions.</summary>
internal sealed class PayAdjustmentRepository(AutoEliteDbContext dbContext)
    : Repository<PayAdjustment>(dbContext), IPayAdjustmentRepository
{
    /// <inheritdoc />
    public void Remove(PayAdjustment adjustment) => Aggregates.Remove(adjustment);
}

/// <summary>Loads and adds the closed months.</summary>
internal sealed class PayPeriodRepository(AutoEliteDbContext dbContext) : Repository<PayPeriod>(dbContext), IPayPeriodRepository
{
    /// <inheritdoc />
    public Task<DateOnly?> GetLastMonthAsync(CancellationToken cancellationToken = default) =>
        Aggregates.MaxAsync(period => (DateOnly?)period.Month, cancellationToken);
}
