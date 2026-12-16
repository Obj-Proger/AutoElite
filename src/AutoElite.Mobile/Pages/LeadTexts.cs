using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The words of a lead in the language of the user: the line about where it came from and where it is in the funnel.</summary>
internal static class LeadTexts
{
    /// <summary>The status of a lead in the funnel.</summary>
    /// <param name="status">The status.</param>
    /// <returns>Its name.</returns>
    public static string StatusOf(LeadStatus? status) => status switch
    {
        LeadStatus.InProgress => AppTexts.Get("Lead.InProgress"),
        LeadStatus.Converted => AppTexts.Get("Lead.Converted"),
        LeadStatus.Lost => AppTexts.Get("Lead.Lost"),
        _ => AppTexts.Get("Lead.New")
    };

    /// <summary>The source, the licence category wanted and the arrival of a lead, as a line.</summary>
    /// <param name="source">The name of the source, in the language of the user.</param>
    /// <param name="category">The licence category wanted, if known.</param>
    /// <param name="createdAtUtc">When the lead arrived.</param>
    /// <returns>The line.</returns>
    public static string DetailsOf(string? source, LicenseCategory? category, DateTimeOffset? createdAtUtc) =>
        LessonTexts.DetailsOf(
            source,
            category is { } wanted ? AppTexts.Format("Lead.Category", CategoryNames.Of(wanted)) : null,
            createdAtUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));

    /// <summary>The text with its first letter in capitals, for a name that starts a line or stands alone.</summary>
    /// <param name="text">The text, such as «понедельник».</param>
    /// <returns>The text, such as «Понедельник», or <see langword="null"/> without one.</returns>
    public static string? Capitalized(string? text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];
}
