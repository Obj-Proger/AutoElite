using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A part of the payment schedule of a contract as a row: paid in green, overdue in red with the days, and those ahead,
/// with what is paid of a part paid in part.
/// </summary>
public sealed class SchedulePartEntry
{
    /// <summary>Gets the number of the part, such as «2 часть».</summary>
    public required string Title { get; init; }

    /// <summary>Gets when it is due and how it stands.</summary>
    public required string Caption { get; init; }

    /// <summary>Gets the amount of the part with its currency.</summary>
    public required string Amount { get; init; }

    /// <summary>Gets how the part stands: success when paid, danger when overdue, neutral when ahead.</summary>
    public StatusTone Tone { get; init; }

    /// <summary>Makes the rows of the schedule of a contract.</summary>
    /// <param name="money">The money of the contract.</param>
    /// <param name="today">The current day.</param>
    /// <param name="showsReminders">Whether a part says when the customer was last reminded of it.</param>
    /// <returns>The rows, in the order the parts are due.</returns>
    public static IReadOnlyList<SchedulePartEntry> Of(ContractMoneyDetails? money, DateOnly today, bool showsReminders) =>
        [.. (money?.Schedule ?? []).Select(part => Of(part, money!.Currency, today, showsReminders))];

    /// <summary>Gives what to pay next: what is overdue, or else the rest of the nearest unpaid part.</summary>
    /// <param name="money">The money of the contract.</param>
    /// <returns>The sum, or <see langword="null"/> when nothing is due by the schedule.</returns>
    public static double? NextPayment(ContractMoneyDetails? money)
    {
        var unpaid = Unpaid(money).ToList();
        var overdue = OverdueOf(money);
        if (overdue > 0)
            return overdue;

        return unpaid.FirstOrDefault() is { } next ? Left(next) : null;
    }

    /// <summary>Gives the sum of the parts that are overdue and not yet paid.</summary>
    /// <param name="money">The money of the contract.</param>
    /// <returns>The sum; 0 when nothing is overdue.</returns>
    public static double OverdueOf(ContractMoneyDetails? money) =>
        Unpaid(money).Where(part => part.DaysOverdue is > 0).Sum(Left);

    /// <summary>Gives the parts that are not paid in full, in the order they are due.</summary>
    /// <param name="money">The money of the contract.</param>
    /// <returns>The parts.</returns>
    public static IEnumerable<InstallmentDetails> Unpaid(ContractMoneyDetails? money) =>
        (money?.Schedule ?? []).Where(part => part.IsPaid != true);

    /// <summary>Gives what is left to pay of a part.</summary>
    /// <param name="part">The part.</param>
    /// <returns>The sum.</returns>
    public static double Left(InstallmentDetails part) => Math.Max(0, (part.Amount ?? 0) - (part.PaidAmount ?? 0));

    /// <summary>Writes a day of a schedule: «17 янв», with the year only when it is not the current one.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The day in the language of the user.</returns>
    public static string DayOf(Date? day, DateOnly today)
    {
        if (day is not { } value)
            return string.Empty;

        var date = new DateOnly(value.Year, value.Month, value.Day);

        return date.ToString(date.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.CurrentCulture).TrimEnd('.');
    }

    private static SchedulePartEntry Of(InstallmentDetails part, string? currency, DateOnly today, bool showsReminders)
    {
        var due = DayOf(part.DueDate, today);
        var caption = part switch
        {
            { IsPaid: true } => AppTexts.Format("Part.Paid", due),
            { DaysOverdue: > 0 and var days } => AppTexts.Format("Part.Overdue", due, AppCounts.Days(days)),
            _ => AppTexts.Format("Part.Due", due)
        };
        if (part.IsPaid != true && part.PaidAmount is > 0)
            caption += " · " + AppTexts.Format("Part.PaidSome", ContractsViewModel.MoneyOf(part.PaidAmount, currency));
        if (showsReminders && part.IsPaid != true && part.RemindedOn is { } reminded)
            caption += " · " + AppTexts.Format("Part.Reminded", DayOf(reminded, today));

        return new SchedulePartEntry
        {
            Title = AppTexts.Format("Part.Title", part.Number ?? 0),
            Caption = caption,
            Amount = ContractsViewModel.MoneyOf(part.Amount, currency),
            Tone = part.IsPaid == true ? StatusTone.Success : part.DaysOverdue is > 0 ? StatusTone.Danger : StatusTone.Neutral
        };
    }
}
