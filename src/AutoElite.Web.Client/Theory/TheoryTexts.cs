using System.Globalization;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Theory;

/// <summary>
/// The words of the theory: academic hours, the days and the times of the lessons, their formats, the states of the topics
/// of a programme and the kinds of materials. Each text is named by its own key, so that a check of the texts finds every
/// key in use.
/// </summary>
public static class TheoryTexts
{
    /// <summary>Gives a number of academic hours, such as "3 ac. h".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="hours">The number of hours.</param>
    /// <returns>The hours as the site shows them.</returns>
    public static string Hours(this IStringLocalizer<WebTexts> L, int hours)
    {
        ArgumentNullException.ThrowIfNull(L);

        return string.Format(CultureInfo.CurrentCulture, L["Theory.Hours"], hours);
    }

    /// <summary>Gives the day a date of the API names.</summary>
    /// <param name="date">The date.</param>
    /// <returns>The day, or <see langword="null"/> when there is none.</returns>
    public static DateOnly? DayOf(Date? date) => date is { } value ? new DateOnly(value.Year, value.Month, value.Day) : null;

    /// <summary>Gives the date of the API for a day.</summary>
    /// <param name="day">The day.</param>
    /// <returns>The date.</returns>
    public static Date DateOf(DateOnly day) => new(day.Year, day.Month, day.Day);

    /// <summary>Gives a day short, such as «8 мар», with the year when it is not this one.</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">Today, whose year is left out.</param>
    /// <returns>The day as the site shows it.</returns>
    public static string Day(DateOnly day, DateOnly today) =>
        day.ToString(day.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.CurrentCulture).TrimEnd('.');

    /// <summary>Gives a day with its weekday, such as «Пн 11 янв».</summary>
    /// <param name="day">The day.</param>
    /// <returns>The day as the lists of lessons show it.</returns>
    public static string WeekDay(DateOnly day) =>
        Capital(day.ToString("ddd d MMM", CultureInfo.CurrentCulture).Replace(".", string.Empty, StringComparison.Ordinal));

    /// <summary>Gives the day and the time of a lesson, such as «Пн 11 янв 18:30–21:05».</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The day and the time in the user's time zone.</returns>
    public static string Lesson(DateTimeOffset start, DateTimeOffset end, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        var from = TimeZoneInfo.ConvertTime(start, time.LocalTimeZone);

        return $"{WeekDay(DateOnly.FromDateTime(from.DateTime))} {Span(start, end, time)}";
    }

    /// <summary>Gives the time of a lesson, such as «18:30–21:05».</summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>The time in the user's time zone.</returns>
    public static string Span(DateTimeOffset start, DateTimeOffset end, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        var from = TimeZoneInfo.ConvertTime(start, time.LocalTimeZone);
        var to = TimeZoneInfo.ConvertTime(end, time.LocalTimeZone);

        return $"{from:HH:mm}–{to:HH:mm}";
    }

    /// <summary>Gives the name of the format of a lesson or a group.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="format">The format.</param>
    /// <returns>The name.</returns>
    public static string FormatName(this IStringLocalizer<WebTexts> L, LessonFormat? format) =>
        format == LessonFormat.Online ? L["Theory.Online"] : L["Theory.InPerson"];

    /// <summary>Gives the name of the format of a group.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="format">The format.</param>
    /// <returns>The name.</returns>
    public static string FormatName(this IStringLocalizer<WebTexts> L, GroupFormat? format) => format switch
    {
        GroupFormat.Online => L["Theory.Online"],
        GroupFormat.SelfStudy => L["Theory.SelfStudy"],
        _ => L["Theory.InPerson"]
    };

    /// <summary>Gives the name of a kind of material of a topic.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The kind.</param>
    /// <returns>The name.</returns>
    public static string KindName(this IStringLocalizer<WebTexts> L, MaterialKind? kind) => kind switch
    {
        MaterialKind.Link => L["Material.Link"],
        MaterialKind.Video => L["Material.Video"],
        MaterialKind.Article => L["Material.Article"],
        _ => L["Material.File"]
    };

    /// <summary>Gives the icon of a kind of material of a topic.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The name of the icon.</returns>
    public static string KindIcon(MaterialKind? kind) => kind switch
    {
        MaterialKind.Link => "external-link",
        MaterialKind.Video => "play",
        MaterialKind.Article => "file-text",
        _ => "paperclip"
    };

    /// <summary>Gives when the materials of a topic open to the students.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="visibility">The rule of the school.</param>
    /// <returns>The name.</returns>
    public static string VisibilityName(this IStringLocalizer<WebTexts> L, MaterialVisibility? visibility) => visibility switch
    {
        MaterialVisibility.All => L["Theory.VisibleAll"],
        MaterialVisibility.ByInstructor => L["Theory.VisibleByInstructor"],
        _ => L["Theory.VisibleAfterLesson"]
    };

    /// <summary>Gives the name of a way a missed topic is made up.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The way.</param>
    /// <returns>The name.</returns>
    public static string CreditName(this IStringLocalizer<WebTexts> L, TopicCreditKind? kind) =>
        kind == TopicCreditKind.SelfStudy ? L["Theory.CreditSelfStudy"] : L["Theory.CreditIndividual"];

    /// <summary>Gives what a material is and how long it takes, such as «Видео · 18 мин» or «Файл · 1,2 МБ».</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="material">The material.</param>
    /// <returns>The line under the title of the material.</returns>
    public static string MaterialCaption(this IStringLocalizer<WebTexts> L, TopicMaterialItem material)
    {
        ArgumentNullException.ThrowIfNull(material);
        var kind = L.KindName(material.Kind);
        var detail = material.Kind switch
        {
            MaterialKind.File when material.FileSizeBytes is { } bytes => Size(L, bytes),
            MaterialKind.Link when Uri.TryCreate(material.Url, UriKind.Absolute, out var link) => link.Host,
            MaterialKind.Video when material.Minutes is { } minutes => string.Format(CultureInfo.CurrentCulture, L["Material.Minutes"], minutes),
            MaterialKind.Article when material.Minutes is { } minutes => string.Format(CultureInfo.CurrentCulture, L["Material.ReadingMinutes"], minutes),
            _ => null
        };

        return detail is null ? kind : $"{kind} · {detail}";
    }

    /// <summary>Gives the size of a file, such as «1,2 МБ» or «340 КБ».</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The size as the site shows it.</returns>
    public static string Size(IStringLocalizer<WebTexts> L, long bytes)
    {
        ArgumentNullException.ThrowIfNull(L);

        return bytes >= 1024 * 1024
            ? string.Format(CultureInfo.CurrentCulture, L["Material.Megabytes"], Math.Round(bytes / 1024d / 1024d, 1))
            : string.Format(CultureInfo.CurrentCulture, L["Material.Kilobytes"], Math.Max(1, bytes / 1024));
    }

    /// <summary>Gives a part of a topic a lesson covers, such as «Дорожные знаки · 3–4 из 17».</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="part">The part.</param>
    /// <returns>The part as the lists of lessons show it.</returns>
    public static string Part(this IStringLocalizer<WebTexts> L, LessonPartItem part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return part.FirstHour == part.LastHour
            ? string.Format(CultureInfo.CurrentCulture, L["Programme.PartOne"], part.Title, part.FirstHour, part.TopicHours)
            : string.Format(CultureInfo.CurrentCulture, L["Programme.Part"], part.Title, part.FirstHour, part.LastHour, part.TopicHours);
    }

    /// <summary>Gives the parts of topics a lesson covers, one after another.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="parts">The parts.</param>
    /// <returns>The parts joined by «+».</returns>
    public static string Parts(this IStringLocalizer<WebTexts> L, IEnumerable<LessonPartItem>? parts) =>
        string.Join(" + ", (parts ?? []).Select(L.Part));

    /// <summary>Tells what a lesson planned or moved overlaps.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="conflict">The lesson overlapped.</param>
    /// <param name="time">The clock, whose time zone is the user's.</param>
    /// <returns>Who or what is busy, and when.</returns>
    public static string Conflict(this IStringLocalizer<WebTexts> L, ScheduleConflict conflict, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(conflict);
        var span = Span(conflict.StartUtc ?? default, conflict.EndUtc ?? default, time);

        return conflict.Kind switch
        {
            ScheduleConflictKind.Classroom => string.Format(CultureInfo.CurrentCulture, L["Wizard.ClassroomBusy"], conflict.GroupName, span),
            ScheduleConflictKind.Instructor => string.Format(CultureInfo.CurrentCulture, L["Wizard.InstructorBusy"], conflict.GroupName, span),
            _ => string.Format(CultureInfo.CurrentCulture, L["Wizard.GroupBusy"], span)
        };
    }

    private static string Capital(string text) =>
        text.Length == 0 ? text : string.Concat(char.ToUpper(text[0], CultureInfo.CurrentCulture).ToString(), text[1..]);
}
