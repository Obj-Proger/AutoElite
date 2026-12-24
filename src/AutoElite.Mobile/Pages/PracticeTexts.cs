using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The texts of the driving practice: hours, what a missed lesson costs, and what a student waits for.</summary>
internal static class PracticeTexts
{
    /// <summary>Gets the days of the week from Monday, as the API names them.</summary>
    public static IReadOnlyList<DayOfWeekObject> WeekDays { get; } =
    [
        DayOfWeekObject.Monday,
        DayOfWeekObject.Tuesday,
        DayOfWeekObject.Wednesday,
        DayOfWeekObject.Thursday,
        DayOfWeekObject.Friday,
        DayOfWeekObject.Saturday,
        DayOfWeekObject.Sunday
    ];

    /// <summary>Gives the short name of a day of the week, such as "Mon".</summary>
    /// <param name="day">The day.</param>
    /// <returns>The name in the language of the device.</returns>
    public static string DayName(DayOfWeekObject day) =>
        CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(Enum.Parse<DayOfWeek>(day.ToString()));

    /// <summary>Gives a number of hours without needless zeros, such as "1.5".</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The number.</returns>
    public static string Number(double? hours) => (hours ?? 0).ToString("0.##", CultureInfo.CurrentCulture);

    /// <summary>Gives the last name with the initials, such as "Petrov A. I.", which fits a narrow card.</summary>
    /// <param name="fullName">The full name, the last name first.</param>
    /// <returns>The short name.</returns>
    public static string ShortName(string? fullName)
    {
        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length == 0
            ? string.Empty
            : string.Join(' ', parts.Skip(1).Select(part => $"{part[0]}.").Prepend(parts[0]));
    }

    /// <summary>Gives the name of the gearbox.</summary>
    /// <param name="transmission">The gearbox.</param>
    /// <returns>The name.</returns>
    public static string Gearbox(Transmission? transmission) => transmission switch
    {
        null => string.Empty,
        Transmission.Automatic => AppTexts.Get("OfferSlot.Automatic"),
        _ => AppTexts.Get("OfferSlot.Manual")
    };

    /// <summary>Gives the moment until which a lesson is cancelled for free.</summary>
    /// <param name="practice">The practice of the contract, with the rules of the school.</param>
    /// <param name="start">The start of the lesson.</param>
    /// <returns>The moment, or <see langword="null"/> when a cancellation never costs anything.</returns>
    public static DateTimeOffset? FreeUntil(ContractPractice? practice, DateTimeOffset start) =>
        practice?.MissedLesson is null or MissedLessonConsequence.Nothing
            ? null
            : start.AddHours(-(practice.FreeCancellationHours ?? 0));

    /// <summary>Gives until when a lesson can be cancelled for free, or what cancelling costs already.</summary>
    /// <param name="practice">The practice of the contract, with the rules of the school.</param>
    /// <param name="start">The start of the lesson.</param>
    /// <param name="now">The present moment.</param>
    /// <returns>The text, or <see langword="null"/> when a cancellation never costs anything.</returns>
    public static string? CancellationTerms(ContractPractice practice, DateTimeOffset start, DateTimeOffset now)
    {
        if (FreeUntil(practice, start) is not { } deadline)
            return null;

        return deadline <= now
            ? AppTexts.Format("Booking.NoFreeCancellation", CostOf(practice))
            : AppTexts.Format(
                "Booking.FreeUntil", deadline.ToLocalTime().ToString("ddd d MMM, HH:mm", CultureInfo.CurrentCulture), CostOf(practice));
    }

    /// <summary>Gives what a late cancellation or a missed lesson costs.</summary>
    /// <param name="practice">The practice of the contract, with the rules of the school.</param>
    /// <returns>The text.</returns>
    public static string CostOf(ContractPractice practice)
    {
        ArgumentNullException.ThrowIfNull(practice);

        return practice.MissedLesson == MissedLessonConsequence.ChargeService
            ? AppTexts.Format(
                "Booking.CostService",
                practice.MissedLessonService,
                ContractsViewModel.MoneyOf(practice.MissedLessonPrice ?? 0, practice.Currency))
            : AppTexts.Get("Booking.CostHours");
    }

    /// <summary>Gives what a late cancellation or a missed lesson came to: hours burned, a service, or given back.</summary>
    /// <param name="booking">The booking.</param>
    /// <returns>The text, or <see langword="null"/> when it cost nothing.</returns>
    public static string? ConsequenceOf(DrivingBookingItem booking)
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (booking.ForgivenAtUtc is not null)
            return AppTexts.Get("Missed.Forgiven");

        if (booking.BurnedHours is > 0 and var hours)
            return AppTexts.Format("Missed.Burned", Number(hours));

        return string.IsNullOrWhiteSpace(booking.ChargedService) ? null : AppTexts.Format("Missed.Charged", booking.ChargedService);
    }

    /// <summary>Tells whether what a missed lesson cost can be given back to the student.</summary>
    /// <param name="booking">The booking.</param>
    /// <returns><see langword="true"/> while hours are burned or a service is charged.</returns>
    public static bool CanForgive(DrivingBookingItem booking)
    {
        ArgumentNullException.ThrowIfNull(booking);

        return booking.ForgivenAtUtc is null && (booking.BurnedHours is > 0 || !string.IsNullOrWhiteSpace(booking.ChargedService));
    }

    /// <summary>Gives what a student waits for: the days, the hours, until when and whose windows.</summary>
    /// <param name="waiting">The entry of the waiting list.</param>
    /// <returns>The text.</returns>
    public static string WaitingFor(WaitingListItem waiting)
    {
        ArgumentNullException.ThrowIfNull(waiting);
        var days = WeekDays.Where(day => waiting.Days?.Contains(day) == true).ToList();

        return LessonTexts.DetailsOf(
            days.Count is 0 or 7 ? AppTexts.Get("Waiting.AnyDay") : string.Join(", ", days.Select(DayName)),
            waiting is { FromTime: { } from, ToTime: { } to }
                ? string.Create(CultureInfo.InvariantCulture, $"{from.Hour:00}:{from.Minute:00}–{to.Hour:00}:{to.Minute:00}")
                : null,
            waiting.UntilDate is { } until
                ? AppTexts.Format("Waiting.Until", until.DateTime.ToString("d MMMM", CultureInfo.CurrentCulture))
                : null,
            waiting.InstructorName is { Length: > 0 } name ? ShortName(name) : AppTexts.Get("Waiting.AnyInstructor"));
    }
}
