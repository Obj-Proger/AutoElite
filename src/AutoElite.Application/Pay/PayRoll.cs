using AutoElite.Application.Settings;

namespace AutoElite.Application.Pay;

/// <summary>
/// Works out the pay of a month: a closed one as it was closed; an open one from the lessons, the rates and the adjustments,
/// and the first open one also with the differences of the closed months.
/// </summary>
internal sealed class PayRoll(
    IPayQueries queries, IPayPeriodRepository periods, SchoolSettingsProvider settingsProvider, LocalTimes localTimes, TimeProvider timeProvider)
{
    /// <summary>Gives the first day of the month of a day.</summary>
    /// <param name="day">The day.</param>
    public static DateOnly MonthOf(DateOnly day) => new(day.Year, day.Month, 1);

    /// <summary>Gets the current day of the school.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<DateOnly> TodayAsync(CancellationToken cancellationToken) =>
        localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, null, cancellationToken);

    /// <summary>Checks that the month of a day is open, so that its pay may still change.</summary>
    /// <param name="day">Any day of the month.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckOpenAsync(DateOnly day, CancellationToken cancellationToken) =>
        await periods.GetLastMonthAsync(cancellationToken) is { } last && MonthOf(day) <= last
            ? Result.Failure(ApplicationErrors.Pay.MonthClosed)
            : Result.Success();

    /// <summary>Works out the pay of everyone for a month.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<PayMonth> GetAsync(DateOnly month, CancellationToken cancellationToken)
    {
        var closed = await queries.GetPeriodsAsync(cancellationToken);
        if (closed.FirstOrDefault(period => period.Month == month) is { } own)
        {
            return new PayMonth(
                month, own.ClosedAtUtc, own.Currency,
                own.Statements.ToDictionary(statement => statement.UserId, statement => statement.Lines),
                new Dictionary<Guid, int>());
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);
        var zone = await localTimes.GetTimeZoneAsync(null, cancellationToken);
        var isFirstOpen = closed.Count > 0 && closed[^1].Month.AddMonths(1) == month;
        var (startUtc, endUtc) = (StartOf(isFirstOpen ? closed[0].Month : month, zone), StartOf(month.AddMonths(1), zone));
        var work = (await queries.GetWorkAsync(startUtc, endUtc, null, cancellationToken))
            .ToLookup(row => row.UserId, row => new PaidWork(row.Kind, DayOf(row.StartUtc, zone), row.Hours));
        var rates = (await queries.GetRatesAsync(null, cancellationToken)).ToLookup(rate => rate.UserId);
        var adjustments = (await queries.GetAdjustmentsAsync(month, cancellationToken)).ToLookup(item => item.UserId);
        var before = isFirstOpen ? closed : [];
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var unmarked = await queries.CountUnmarkedAsync(
            StartOf(month, zone), nowUtc < endUtc ? nowUtc : endUtc, cancellationToken);

        var people = work.Select(group => group.Key)
            .Union(rates.Select(group => group.Key))
            .Union(adjustments.Select(group => group.Key))
            .Union(before.SelectMany(period => period.Statements, (_, statement) => statement.UserId));
        var lines = new Dictionary<Guid, IReadOnlyList<PayLine>>();
        foreach (var userId in people)
        {
            var ownRates = rates[userId].ToList();
            List<PayLine> pay =
            [
                .. PayCalculator.ForWork(month, work[userId], ownRates),
                .. adjustments[userId].Select(item => new PayLine(PayLineKind.Adjustment, null, null, item.Amount, null, item.Reason)),
                .. Corrections(before, userId, work[userId], ownRates)
            ];
            if (pay.Count > 0)
                lines[userId] = pay;
        }

        return new PayMonth(month, null, settings.DefaultCurrency.Code, lines, unmarked);
    }

    /// <summary>Gives the UTC time a month starts at in the time zone of the school.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="zone">The time zone.</param>
    public static DateTime StartOf(DateOnly month, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(month.ToDateTime(TimeOnly.MinValue), zone);

    private static DateOnly DayOf(DateTime utc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));

    private static IEnumerable<PayLine> Corrections(
        IReadOnlyList<PayPeriod> closed, Guid userId, IEnumerable<PaidWork> work, IReadOnlyCollection<PayRate> rates)
    {
        var paid = closed.ToDictionary(
            period => period.Month,
            period => period.Statements.FirstOrDefault(statement => statement.UserId == userId)?.Lines ?? []);

        return paid
            .Select(month => PayCalculator.Correction(
                month.Key,
                PayCalculator.ForWork(month.Key, work, rates),
                month.Value,
                paid.Values.SelectMany(lines => lines)
                    .Where(line => line.Kind == PayLineKind.Correction && line.ForMonth == month.Key)))
            .OfType<PayLine>();
    }
}

/// <summary>The pay of a month.</summary>
/// <param name="Month">The first day of the month.</param>
/// <param name="ClosedAtUtc">When it was closed, or <see langword="null"/> while it is open.</param>
/// <param name="Currency">The code of the currency.</param>
/// <param name="Lines">The lines of each staff member who has some.</param>
/// <param name="Unmarked">How many lessons that are over each staff member has not marked.</param>
internal sealed record PayMonth(
    DateOnly Month,
    DateTime? ClosedAtUtc,
    string Currency,
    IReadOnlyDictionary<Guid, IReadOnlyList<PayLine>> Lines,
    IReadOnlyDictionary<Guid, int> Unmarked);
