using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The warning that the person of a lead may have come before: the earlier leads and the students with the same phone
/// number or email address, the first of them named and the rest counted, with the page of the first to open and, when
/// it is a lost lead, the lead to take back into work in place of a new one.
/// </summary>
public sealed class MatchWarning
{
    // The earlier leads and students named in the warning; the rest are counted.
    private const int Named = 2;

    private MatchWarning(string text, Func<Task> open, Guid? lostLeadId, string? lostLeadName)
    {
        Text = text;
        OpenAsync = open;
        LostLeadId = lostLeadId;
        LostLeadName = lostLeadName;
    }

    /// <summary>Gets the warning, such as «Возможно, этот человек уже обращался: заявка «…» от 12.03.2026».</summary>
    public string Text { get; }

    /// <summary>Gets what opens the page of the first match, a lead or a student.</summary>
    public Func<Task> OpenAsync { get; }

    /// <summary>Gets the first match when it is a lost lead, which can be taken back into work, or <see langword="null"/>.</summary>
    public Guid? LostLeadId { get; }

    /// <summary>Gets the name of the person of the lost lead, for its page.</summary>
    public string? LostLeadName { get; }

    /// <summary>Makes the warning of the leads and students found.</summary>
    /// <param name="matches">The leads and the students found.</param>
    /// <returns>The warning, or <see langword="null"/> when nothing was found.</returns>
    public static MatchWarning? Of(LeadMatches matches)
    {
        ArgumentNullException.ThrowIfNull(matches);

        var leads = (matches.Leads ?? []).OfType<LeadMatchItem>().Where(lead => lead.Id is not null).ToList();
        var students = (matches.Students ?? []).OfType<StudentMatchItem>().Where(student => student.UserId is not null).ToList();
        var named = leads.Select(NameOf).Concat(students.Select(NameOf)).ToList();
        if (named.Count == 0)
            return null;

        var text = string.Join(", ", named.Take(Named));
        if (named.Count > Named)
            text = string.Concat(text, " ", AppTexts.Format("LeadMatch.More", named.Count - Named));

        if (leads is [var lead, ..])
        {
            var name = lead.ContactName ?? string.Empty;
            var request = new LeadRequest(lead.Id!.Value, name);

            return new MatchWarning(
                AppTexts.Format("LeadMatch.Text", text),
                () => Routes.OpenAsync(Routes.Lead, new Dictionary<string, object> { [LeadViewModel.LeadParameter] = request }),
                lead.Status == LeadStatus.Lost ? request.LeadId : null,
                name);
        }

        var student = new StudentRequest(students[0].UserId!.Value, students[0].FullName ?? string.Empty);

        return new MatchWarning(
            AppTexts.Format("LeadMatch.Text", text),
            () => Routes.OpenAsync(
                Routes.ManagedStudent, new Dictionary<string, object> { [ManagedStudentViewModel.StudentParameter] = student }),
            null,
            null);
    }

    private static string NameOf(LeadMatchItem lead)
    {
        var date = lead.CreatedAtUtc?.ToLocalTime().ToString("d", CultureInfo.CurrentCulture) ?? string.Empty;
        var name = lead.ContactName ?? string.Empty;

        return lead.Status == LeadStatus.Lost && !string.IsNullOrWhiteSpace(lead.LostReasonName)
            ? AppTexts.Format("LeadMatch.LostLead", name, date, lead.LostReasonName)
            : AppTexts.Format("LeadMatch.Lead", name, date);
    }

    private static string NameOf(StudentMatchItem student) =>
        string.IsNullOrWhiteSpace(student.ContractNumber)
            ? AppTexts.Format("LeadMatch.Student", student.FullName ?? string.Empty)
            : AppTexts.Format("LeadMatch.StudentWithContract", student.FullName ?? string.Empty, student.ContractNumber);
}
