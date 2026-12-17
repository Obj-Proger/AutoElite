using System.Globalization;
using AutoElite.Web.Common;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Leads;

/// <summary>The planned contacts with leads: which are due today, and how the lists write their time.</summary>
public static class LeadContacts
{
    /// <summary>Gives the end of today in the user's time zone, before which the contacts are due today.</summary>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The moment the next day begins.</returns>
    public static DateTimeOffset EndOfToday(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        var tomorrow = time.GetLocalNow().Date.AddDays(1);

        return new DateTimeOffset(tomorrow, time.LocalTimeZone.GetUtcOffset(tomorrow));
    }

    /// <summary>Tells whether the time of a contact has passed.</summary>
    /// <param name="moment">The time of the contact.</param>
    /// <param name="time">The clock.</param>
    /// <returns><see langword="true"/> if the contact is overdue.</returns>
    public static bool IsOverdue(DateTimeOffset moment, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        return moment < time.GetUtcNow();
    }

    /// <summary>Gives the time of a contact as the lists write it, with «overdue» once it has passed.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="moment">The time of the contact.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The time, such as «сегодня, 13:30» or «вчера, 18:00 · просрочено».</returns>
    public static string When(IStringLocalizer<WebTexts> L, DateTimeOffset moment, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(L);

        var when = Moments.Short(L, moment, time);

        return IsOverdue(moment, time)
            ? string.Format(CultureInfo.CurrentCulture, L["LeadContact.Overdue"], when)
            : when;
    }

    /// <summary>The hour of the morning the quick choices plan a contact for.</summary>
    private const int MorningHour = 10;

    /// <summary>Gives the usual times of a next contact: in two hours, tomorrow morning, in three days and in a week.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The names of the choices with their local times; the time in two hours is rounded up to a quarter.</returns>
    public static IReadOnlyList<(string Name, DateTime At)> QuickChoices(IStringLocalizer<WebTexts> L, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(time);

        var now = time.GetLocalNow().DateTime;
        var soon = now.AddHours(2);
        var morning = now.Date.AddHours(MorningHour);

        return
        [
            (L["NextContact.InTwoHours"], soon.Date.AddMinutes(Math.Ceiling(soon.TimeOfDay.TotalMinutes / 15) * 15)),
            (L["NextContact.TomorrowMorning"], morning.AddDays(1)),
            (L["NextContact.InThreeDays"], morning.AddDays(3)),
            (L["NextContact.InAWeek"], morning.AddDays(7))
        ];
    }
}

/// <summary>A next contact being planned in a form: the local date and time, and what to do.</summary>
public sealed class ContactPlan
{
    /// <summary>Gets or sets the day of the contact.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>Gets or sets the time of the contact.</summary>
    public TimeOnly? Time { get; set; }

    /// <summary>Gets or sets what to do, or an empty text.</summary>
    public string Note { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether both the date and the time are given.</summary>
    public bool IsSet => Date is not null && Time is not null;

    /// <summary>Sets the date and the time to a local moment, to the minute.</summary>
    /// <param name="at">The local moment.</param>
    public void Set(DateTime at)
    {
        Date = DateOnly.FromDateTime(at);
        Time = new TimeOnly(at.Hour, at.Minute);
    }

    /// <summary>Clears the date, the time and the note.</summary>
    public void Clear()
    {
        Date = null;
        Time = null;
        Note = string.Empty;
    }

    /// <summary>Tells whether the plan is set to a local moment, to the minute.</summary>
    /// <param name="at">The local moment.</param>
    /// <returns><see langword="true"/> if the date and the time are those of the moment.</returns>
    public bool Is(DateTime at) => Date == DateOnly.FromDateTime(at) && Time == new TimeOnly(at.Hour, at.Minute);

    /// <summary>Gives the moment of the contact, reading the date and the time in the user's time zone.</summary>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The moment in UTC, or <see langword="null"/> while the date or the time is missing.</returns>
    public DateTimeOffset? MomentIn(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        if (Date is not { } date || Time is not { } clock)
            return null;

        var local = date.ToDateTime(clock);

        return new DateTimeOffset(local, time.LocalTimeZone.GetUtcOffset(local)).ToUniversalTime();
    }
}
