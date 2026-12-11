using System.Globalization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Analytics;

/// <summary>
/// A period of the figures of the school, from its first to its last day, both included. The choices are the current
/// month, the previous month, the current quarter, the current year and a period of the user's own days.
/// </summary>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
public sealed record AnalyticsPeriod(DateOnly From, DateOnly To)
{
    /// <summary>The current month, the choice of the page when the address names none.</summary>
    public const string Month = "Month";

    /// <summary>The previous month.</summary>
    public const string PreviousMonth = "PreviousMonth";

    /// <summary>The current quarter.</summary>
    public const string Quarter = "Quarter";

    /// <summary>The current year.</summary>
    public const string Year = "Year";

    /// <summary>The user's own days.</summary>
    public const string Custom = "Custom";

    /// <summary>Gets the choices in the order of the list.</summary>
    public static IReadOnlyList<string> Choices { get; } = [Month, PreviousMonth, Quarter, Year, Custom];

    /// <summary>Gives the choice named in the address, or the current month when it names none.</summary>
    /// <param name="choice">The choice in the address, if any.</param>
    /// <returns>The choice.</returns>
    public static string ChoiceOf(string? choice) => choice is not null && Choices.Contains(choice) ? choice : Month;

    /// <summary>Gives the days of a choice.</summary>
    /// <param name="choice">The choice.</param>
    /// <param name="today">The current day.</param>
    /// <param name="from">For the user's own days, the first day in the address, as yyyy-MM-dd.</param>
    /// <param name="to">For the user's own days, the last day in the address, as yyyy-MM-dd.</param>
    /// <returns>The period; the user's own days fall back to the current month while they are not both given.</returns>
    public static AnalyticsPeriod Of(string choice, DateOnly today, string? from, string? to)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        switch (choice)
        {
            case PreviousMonth:
                return new AnalyticsPeriod(month.AddMonths(-1), month.AddDays(-1));
            case Quarter:
                var quarter = new DateOnly(today.Year, ((today.Month - 1) / 3 * 3) + 1, 1);
                return new AnalyticsPeriod(quarter, quarter.AddMonths(3).AddDays(-1));
            case Year:
                return new AnalyticsPeriod(new DateOnly(today.Year, 1, 1), new DateOnly(today.Year, 12, 31));
            case Custom when DayOf(from) is { } first && DayOf(to) is { } last:
                return first <= last ? new AnalyticsPeriod(first, last) : new AnalyticsPeriod(last, first);
            default:
                return new AnalyticsPeriod(month, month.AddMonths(1).AddDays(-1));
        }
    }

    /// <summary>Gives a day of the address, written as yyyy-MM-dd.</summary>
    /// <param name="value">The value in the address.</param>
    /// <returns>The day, or <see langword="null"/> when it is not one.</returns>
    public static DateOnly? DayOf(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    /// <summary>Gets the first day for the API.</summary>
    public Date FromDate => new(From.Year, From.Month, From.Day);

    /// <summary>Gets the last day for the API.</summary>
    public Date ToDate => new(To.Year, To.Month, To.Day);

    /// <summary>Gets the months the period touches, from the first, as their first days.</summary>
    public IReadOnlyList<DateOnly> Months
    {
        get
        {
            var months = new List<DateOnly>();
            for (var month = new DateOnly(From.Year, From.Month, 1); month <= To; month = month.AddMonths(1))
                months.Add(month);

            return months;
        }
    }

    /// <summary>Gives the period as the site writes it, such as 1 – 31 дек 2026.</summary>
    /// <returns>The period.</returns>
    public string Text()
    {
        var culture = CultureInfo.CurrentCulture;
        var last = To.ToString("d MMM yyyy", culture);
        var first = From.Year != To.Year ? From.ToString("d MMM yyyy", culture)
            : From.Month != To.Month ? From.ToString("d MMM", culture)
            : From.Day.ToString(culture);

        return $"{first} – {last}".Replace(".", string.Empty, StringComparison.Ordinal);
    }
}
