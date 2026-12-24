using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Authentication;
using AutoElite.Web.Common;
using AutoElite.Web.Paths;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Staff;

/// <summary>The words of the staff in the list and on their cards: who is at work and what needs attention.</summary>
public static class StaffTexts
{
    /// <summary>Tells whether something about a member of the staff waits for the office.</summary>
    /// <param name="person">The member of the staff.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public static bool NeedsAttention(StaffItem person)
    {
        ArgumentNullException.ThrowIfNull(person);

        return person.IsActive != false
            && (person.LacksPapers == true || person.LessonsToMove > 0 || person.Absence?.Status == AbsenceStatus.Requested
                || person.Papers?.Any(paper => paper.State != DueState.Fine) == true);
    }

    /// <summary>Gives the roles of a member of the staff in words.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="person">The member of the staff.</param>
    /// <returns>The names of the roles.</returns>
    public static string RolesOf(this IStringLocalizer<WebTexts> L, StaffItem person)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(person);

        return string.Join(", ", (person.Roles ?? []).Where(role => role is not null).Select(role => L.RoleName(role!.Value.ToString())));
    }

    /// <summary>Gives whether a member of the staff is at work, for their badge.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="person">The member of the staff.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words and the class of the badge.</returns>
    public static (string Text, string Tone) NowOf(this IStringLocalizer<WebTexts> L, StaffItem person, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(person);

        if (person.IsActive == false)
            return (L["Staff.NotWorking"], "muted");

        if (person.Absence is not { } absence)
            return (L["Staff.AtWork"], "success");

        var kind = L.AbsenceName(absence.Kind).ToLower(CultureInfo.CurrentCulture);

        return person.IsAway == true
            ? (Format(L["Staff.AwayUntil"], kind, Days.Of(absence.Until, today)), "warning")
            : absence.Status == AbsenceStatus.Requested
                ? (Format(L["Staff.Asks"], kind, Days.Of(absence.From, today)), "warning")
                : (Format(L["Staff.AwayFrom"], kind, Days.Of(absence.From, today)), "accent");
    }

    /// <summary>Gives the most urgent paper of a member of the staff, or why there is nothing to watch.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="person">The member of the staff.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words and how urgent they are.</returns>
    public static (string Text, DueState State) PapersLine(this IStringLocalizer<WebTexts> L, StaffItem person, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(person);

        if (person.Papers is not { Count: > 0 } papers)
            return person.LacksPapers == true ? (L["Papers.None"], DueState.Soon) : (L["Staff.NoPapersNeeded"], DueState.Fine);

        return papers.Where(paper => paper.State != DueState.Fine).Select(PaperView.Of).OrderByDescending(paper => paper.State).FirstOrDefault()
            is { } urgent ? (L.PaperLine(urgent, today), urgent.State) : (L["Papers.InOrder"], DueState.Fine);
    }

    /// <summary>Gives why somebody is away; the reason is not told to those who may not know it.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="kind">The reason, if the reader may know it.</param>
    /// <returns>The words.</returns>
    public static string AbsenceName(this IStringLocalizer<WebTexts> L, AbsenceKind? kind)
    {
        ArgumentNullException.ThrowIfNull(L);

        return kind switch
        {
            AbsenceKind.Vacation => L["Absence.Vacation"],
            AbsenceKind.SickLeave => L["Absence.SickLeave"],
            AbsenceKind.Other => L["Absence.Other"],
            _ => L["Absence.Hidden"]
        };
    }

    /// <summary>Gives what has become of an absence, for its badge.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="absence">The absence.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words and the class of the badge.</returns>
    public static (string Text, string Tone) StateOf(this IStringLocalizer<WebTexts> L, AbsenceItem absence, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(absence);

        return absence.Status switch
        {
            AbsenceStatus.Requested => (L["Absence.Requested"], "warning"),
            AbsenceStatus.Declined => (L["Absence.Declined"], "danger"),
            AbsenceStatus.Cancelled => (L["Absence.Cancelled"], "muted"),
            _ when PathTexts.DayOf(absence.Until) < today => (L["Absence.Over"], "muted"),
            _ when PathTexts.DayOf(absence.From) <= today => (L["Absence.Now"], "accent"),
            _ => (L["Absence.Approved"], "success")
        };
    }

    private static string Format(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);
}
