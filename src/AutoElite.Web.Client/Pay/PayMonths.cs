using System.Globalization;

namespace AutoElite.Web.Pay;

/// <summary>The months of the hours and the pay, each by its first day.</summary>
public static class PayMonths
{
    /// <summary>Gives the month of a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The first day of the month.</returns>
    public static DateOnly Of(DateOnly day) => new(day.Year, day.Month, 1);

    /// <summary>Reads a month of an address, such as <c>2027-01</c>.</summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <param name="last">The last month that can be shown, which stands for any other text.</param>
    /// <returns>The first day of the month.</returns>
    public static DateOnly Parse(string? text, DateOnly last) =>
        DateOnly.TryParseExact(text + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month) && month < last
            ? month
            : last;
}
