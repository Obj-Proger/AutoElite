using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>Works out what a staff member is due for a month from their hours and rates.</summary>
public static class PayCalculator
{
    /// <summary>Works out the lines for the work of a month; hours on different rates give separate lines.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="work">The work of the staff member; other months are left out.</param>
    /// <param name="rates">Every rate of the staff member.</param>
    /// <returns>The lines, by kind.</returns>
    public static IReadOnlyList<PayLine> ForWork(DateOnly month, IEnumerable<PaidWork> work, IReadOnlyCollection<PayRate> rates)
    {
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(rates);

        var next = month.AddMonths(1);
        var lessons = work
            .Where(entry => entry.Day >= month && entry.Day < next)
            .GroupBy(entry => (entry.Kind, Rate: HourRate(entry, rates)))
            .OrderBy(group => group.Key.Kind)
            .ThenBy(group => group.Key.Rate)
            .Select(group => (group.Key.Kind, group.Key.Rate, Hours: group.Sum(entry => entry.Hours)))
            .Select(line => new PayLine(line.Kind, line.Hours, line.Rate, Round(line.Hours * (line.Rate ?? 0)), null, null));

        return [.. lessons, .. Salaries(month, rates)];
    }

    /// <summary>Gives what a month closed earlier is short of, or has too much, after its lessons were corrected.</summary>
    /// <param name="month">The first day of the closed month.</param>
    /// <param name="now">The lines for the work as it is known now.</param>
    /// <param name="closed">The lines the month was closed with.</param>
    /// <param name="corrected">The corrections for that month made in later closed months.</param>
    /// <returns>The line of the difference, or <see langword="null"/> if there is none.</returns>
    public static PayLine? Correction(
        DateOnly month, IEnumerable<PayLine> now, IEnumerable<PayLine> closed, IEnumerable<PayLine> corrected)
    {
        ArgumentNullException.ThrowIfNull(now);

        var paid = closed.Where(line => line.IsForWork).Concat(corrected).Sum(line => line.Amount);
        var difference = now.Sum(line => line.Amount) - paid;

        return difference == 0 ? null : new PayLine(PayLineKind.Correction, null, null, difference, month, null);
    }

    private static PayRate? RateOn(DateOnly day, IEnumerable<PayRate> rates) =>
        rates.Where(rate => rate.StartsOn <= day).MaxBy(rate => rate.StartsOn);

    private static decimal? HourRate(PaidWork entry, IEnumerable<PayRate> rates)
    {
        var rate = RateOn(entry.Day, rates);

        return entry.Kind switch
        {
            PayLineKind.Theory => rate?.TheoryHour,
            PayLineKind.Exam => rate?.ExamHour,
            PayLineKind.Burnt => rate?.DrivingHour is { } hour ? Round(hour * rate.BurntPercent / 100) : null,
            _ => rate?.DrivingHour
        };
    }

    // A salary that starts, ends or changes within the month is paid for its days.
    private static IEnumerable<PayLine> Salaries(DateOnly month, IReadOnlyCollection<PayRate> rates)
    {
        var days = DateTime.DaysInMonth(month.Year, month.Month);

        return Enumerable.Range(0, days)
            .Select(day => RateOn(month.AddDays(day), rates)?.MonthlySalary ?? 0)
            .Where(salary => salary > 0)
            .GroupBy(salary => salary)
            .Select(group => new PayLine(PayLineKind.Salary, null, group.Key, Round(group.Key * group.Count() / days), null, null));
    }

    private static decimal Round(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
