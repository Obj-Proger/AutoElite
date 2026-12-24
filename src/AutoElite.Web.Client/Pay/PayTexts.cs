using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Contracts;
using AutoElite.Web.Paths;
using AutoElite.Web.Schedule;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Pay;

/// <summary>The words of the hours and the pay of the staff.</summary>
public static class PayTexts
{
    /// <summary>Gives the name of a line of the pay.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="line">The line.</param>
    /// <returns>The name.</returns>
    public static string LineName(this IStringLocalizer<WebTexts> L, PayLine line)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(line);

        return line.Kind switch
        {
            PayLineKind.Adjustment => line.Amount < 0 ? L["Pay.Deduction"] : L["Pay.Addition"],
            PayLineKind.Salary => L["Pay.Salary"],
            PayLineKind.Correction => L["Pay.Correction"],
            _ => L.WorkName(line.Kind)
        };
    }

    /// <summary>Gives the name of a kind of work.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The name.</returns>
    public static string WorkName(this IStringLocalizer<WebTexts> L, PayLineKind? kind)
    {
        ArgumentNullException.ThrowIfNull(L);

        return kind switch
        {
            PayLineKind.Theory => L["Pay.Theory"],
            PayLineKind.Exam => L["Pay.Exams"],
            PayLineKind.Burnt => L["Pay.Burnt"],
            _ => L["Pay.Driving"]
        };
    }

    /// <summary>Gives what a line is counted from: the hours and the rate, the month of a correction or the reason.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="line">The line.</param>
    /// <param name="currency">The currency of the school.</param>
    /// <returns>The words, or <see langword="null"/>.</returns>
    public static string? LineDetails(this IStringLocalizer<WebTexts> L, PayLine line, string? currency)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(line);

        if (line.Kind == PayLineKind.Correction && PathTexts.DayOf(line.ForMonth) is { } month)
            return Format(L["Pay.ForMonth"], MonthName(month));

        if (line.Hours is not { } hours || line.Kind is PayLineKind.Salary or PayLineKind.Adjustment)
            return line.Note;

        var worked = L.HoursOf(hours, line.Kind);

        return line.Rate is { } rate ? $"{worked} × {ContractTexts.Sum(rate, currency)}" : Format(L["Pay.NoRate"], worked);
    }

    /// <summary>Gives a number of hours with its unit: theory counts in academic hours.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="hours">The hours.</param>
    /// <param name="kind">The kind of work.</param>
    /// <returns>The words.</returns>
    public static string HoursOf(this IStringLocalizer<WebTexts> L, double? hours, PayLineKind? kind)
    {
        ArgumentNullException.ThrowIfNull(L);

        return $"{ScheduleTexts.Number(hours)} {(kind == PayLineKind.Theory ? L["Pay.AcademicUnit"] : L["Pay.HourUnit"])}";
    }

    /// <summary>Gives a month in words with its year.</summary>
    /// <param name="month">A day of the month.</param>
    /// <returns>The words, such as "January 2027".</returns>
    public static string MonthName(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);

    private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);
}
