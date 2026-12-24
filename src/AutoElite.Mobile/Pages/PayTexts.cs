using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The words about the hours and the pay of the staff.</summary>
internal static class PayTexts
{
    /// <summary>Gives what a line of the pay is for.</summary>
    /// <param name="line">The line.</param>
    /// <returns>The text.</returns>
    public static string NameOf(PayLine line) => line.Kind switch
    {
        PayLineKind.Adjustment => line.Amount < 0 ? AppTexts.Get("Salary.Deduction") : AppTexts.Get("Salary.Addition"),
        PayLineKind.Salary => AppTexts.Get("Salary.Fixed"),
        PayLineKind.Correction => AppTexts.Get("Salary.Correction"),
        _ => WorkName(line.Kind)
    };

    /// <summary>Gives the name of a kind of work.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The text.</returns>
    public static string WorkName(PayLineKind? kind) => kind switch
    {
        PayLineKind.Theory => AppTexts.Get("Salary.Theory"),
        PayLineKind.Exam => AppTexts.Get("Salary.Exams"),
        PayLineKind.Burnt => AppTexts.Get("Salary.Burnt"),
        _ => AppTexts.Get("Salary.Driving")
    };

    /// <summary>Gives where the amount of a line comes from: the hours with the rate, the month or the note.</summary>
    /// <param name="line">The line.</param>
    /// <param name="currency">The currency of the school.</param>
    /// <returns>The text, or <see langword="null"/>.</returns>
    public static string? DetailsOf(PayLine line, string? currency)
    {
        if (line.Kind == PayLineKind.Correction && PathTexts.DayOf(line.ForMonth) is { } month)
            return DayTexts.Month(month);

        if (line.Hours is not { } hours || line.Kind is PayLineKind.Salary or PayLineKind.Adjustment)
            return line.Note;

        var worked = HoursOf(hours, line.Kind);

        return line.Rate is { } rate
            ? $"{worked} × {ContractsViewModel.MoneyOf(rate, currency)}"
            : AppTexts.Format("Salary.NoRate", worked);
    }

    /// <summary>Gives hours of a kind of work: academic ones for theory.</summary>
    /// <param name="hours">The hours.</param>
    /// <param name="kind">The kind of work.</param>
    /// <returns>The text.</returns>
    public static string HoursOf(double? hours, PayLineKind? kind) => kind == PayLineKind.Theory
        ? AppTexts.Format("Salary.Academic", PracticeTexts.Number(hours))
        : AppTexts.Format("Today.Hours", PracticeTexts.Number(hours));
}
