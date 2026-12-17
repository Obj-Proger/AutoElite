using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The words of a lead in the language of the user: the line about where it came from, where it is in the funnel, when
/// its next contact is planned and what its journal tells.
/// </summary>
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

    /// <summary>The time of a planned contact in a list: the time of day today, else the day.</summary>
    /// <param name="at">The moment of the contact.</param>
    /// <param name="now">The moment now.</param>
    /// <returns>The time, such as «15:30», «вчера» or «18 дек.».</returns>
    public static string ContactTimeOf(DateTimeOffset at, DateTimeOffset now)
    {
        var local = at.ToLocalTime();
        var culture = CultureInfo.CurrentCulture;

        return (local.Date - now.ToLocalTime().Date).Days switch
        {
            0 => local.ToString("t", culture),
            -1 => AppTexts.Get("Moments.YesterdayWord"),
            _ => local.ToString("d MMM", culture)
        };
    }

    /// <summary>When a contact is planned, with the day in words near today, and that it is overdue once passed.</summary>
    /// <param name="at">The moment of the contact.</param>
    /// <param name="now">The moment now.</param>
    /// <returns>The moment, such as «Завтра, 10:00» or «Вчера, 15:00 · просрочено».</returns>
    public static string ContactWhenOf(DateTimeOffset at, DateTimeOffset now)
    {
        var local = at.ToLocalTime();
        var culture = CultureInfo.CurrentCulture;
        var clock = local.ToString("t", culture);
        var when = (local.Date - now.ToLocalTime().Date).Days switch
        {
            0 => AppTexts.Format("Moments.Today", clock),
            1 => AppTexts.Format("Moments.Tomorrow", clock),
            -1 => AppTexts.Format("Moments.Yesterday", clock),
            _ => string.Create(culture, $"{local.ToString("ddd, d MMM", culture)}, {clock}")
        };
        when = Capitalized(when) ?? when;

        return at < now ? AppTexts.Format("NextContact.Overdue", when) : when;
    }

    /// <summary>What an entry of the journal of a lead tells: a contact planned, done or taken back, or a manager.</summary>
    /// <param name="activity">The entry.</param>
    /// <returns>The text, or <see langword="null"/> for an entry of a kind this version does not know.</returns>
    public static string? ActivityOf(LeadActivityItem activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var contact = activity.ContactAtUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

        return activity.Kind switch
        {
            LeadActivityKind.NextContactSet when string.IsNullOrWhiteSpace(activity.Text) =>
                AppTexts.Format("LeadJournal.NextContactSet", contact ?? string.Empty),
            LeadActivityKind.NextContactSet =>
                AppTexts.Format("LeadJournal.NextContactSetWithNote", contact ?? string.Empty, activity.Text ?? string.Empty),
            LeadActivityKind.Contacted => AppTexts.Get("LeadJournal.Contacted"),
            LeadActivityKind.NextContactRemoved => AppTexts.Get("LeadJournal.NextContactRemoved"),
            LeadActivityKind.ManagerAssigned when activity.ByUserId is null =>
                AppTexts.Format("LeadJournal.AssignedByQueue", activity.ManagerName ?? string.Empty),
            LeadActivityKind.ManagerAssigned => AppTexts.Format("LeadJournal.ManagerAssigned", activity.ManagerName ?? string.Empty),
            LeadActivityKind.ReturnedToPool => AppTexts.Get("LeadJournal.ReturnedToPool"),
            _ => null
        };
    }

    /// <summary>
    /// Where a lead from the website came from by its advertisement: the source, the medium and the campaign of its
    /// tags, and the page it was sent from.
    /// </summary>
    /// <param name="attribution">The advertisement of the lead, if any.</param>
    /// <returns>The line, or <see langword="null"/> for a lead without tags.</returns>
    public static string? AdvertisementOf(LeadAttributionItem? attribution)
    {
        if (attribution is null)
            return null;

        var tags = string.Join(
            " / ",
            new[] { attribution.Source, attribution.Medium, attribution.Campaign }.Where(tag => !string.IsNullOrWhiteSpace(tag)));
        if (tags.Length == 0)
            return null;

        var page = attribution.LandingPage switch
        {
            null or "" => null,
            "/" => AppTexts.Get("LeadCard.FromHomePage"),
            _ => AppTexts.Format("LeadCard.FromPage", attribution.LandingPage)
        };

        return LessonTexts.DetailsOf(tags, page);
    }

    /// <summary>The text with its first letter in capitals, for a name that starts a line or stands alone.</summary>
    /// <param name="text">The text, such as «понедельник».</param>
    /// <returns>The text, such as «Понедельник», or <see langword="null"/> without one.</returns>
    public static string? Capitalized(string? text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..];
}
