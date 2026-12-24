using AutoElite.Application.Pay;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>The rates kept in memory.</summary>
internal sealed class FakePayRateRepository : InMemoryRepository<PayRate>, IPayRateRepository
{
    public Task<IReadOnlyList<PayRate>> GetOfUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayRate>>([.. Items.Where(rate => rate.UserId == userId)]);
}

/// <summary>The additions and deductions kept in memory.</summary>
internal sealed class FakePayAdjustmentRepository : InMemoryRepository<PayAdjustment>, IPayAdjustmentRepository;

/// <summary>The closed months kept in memory.</summary>
internal sealed class FakePayPeriodRepository : InMemoryRepository<PayPeriod>, IPayPeriodRepository
{
    public Task<DateOnly?> GetLastMonthAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Max(period => (DateOnly?)period.Month));
}

/// <summary>Reads the pay from the repositories in memory and the work the test prepared.</summary>
internal sealed class FakePayQueries(
    FakePayRateRepository rates, FakePayAdjustmentRepository adjustments, FakePayPeriodRepository periods) : IPayQueries
{
    public List<WorkRow> Work { get; } = [];

    public Dictionary<Guid, int> Unmarked { get; } = [];

    public Task<IReadOnlyList<WorkRow>> GetWorkAsync(
        DateTime startUtc, DateTime endUtc, Guid? userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<WorkRow>>(
            [.. Work.Where(row => row.StartUtc >= startUtc && row.StartUtc < endUtc && (userId is null || row.UserId == userId))]);

    public Task<IReadOnlyDictionary<Guid, int>> CountUnmarkedAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Unmarked);

    public Task<IReadOnlyList<PayRate>> GetRatesAsync(Guid? userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayRate>>(
            [.. rates.Items.Where(rate => userId is null || rate.UserId == userId).OrderByDescending(rate => rate.StartsOn)]);

    public Task<IReadOnlyList<PayAdjustment>> GetAdjustmentsAsync(DateOnly month, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayAdjustment>>([.. adjustments.Items.Where(item => item.Month == month)]);

    public Task<IReadOnlyList<PayPeriod>> GetPeriodsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PayPeriod>>([.. periods.Items.OrderBy(period => period.Month)]);
}
