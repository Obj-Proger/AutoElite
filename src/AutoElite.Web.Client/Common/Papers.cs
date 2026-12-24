using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Web.Paths;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Common;

/// <summary>A paper with a term, of a car or of a member of the staff, as the cards show it.</summary>
/// <param name="Id">The identifier of the paper.</param>
/// <param name="KindId">The kind, an item of a list of the school.</param>
/// <param name="KindName">The name of the kind.</param>
/// <param name="Number">The number, if any.</param>
/// <param name="ValidFrom">The first day, if any.</param>
/// <param name="ValidUntil">The last day, or <see langword="null"/> without a term.</param>
/// <param name="Note">A note, if any.</param>
/// <param name="State">How close the end is.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record PaperView(
    Guid Id,
    Guid KindId,
    string KindName,
    string? Number,
    DateOnly? ValidFrom,
    DateOnly? ValidUntil,
    string? Note,
    DueState State,
    int FileCount)
{
    /// <summary>Gives a paper of a car.</summary>
    /// <param name="paper">The paper.</param>
    /// <returns>The paper as the cards show it.</returns>
    public static PaperView Of(VehiclePaperItem paper)
    {
        ArgumentNullException.ThrowIfNull(paper);

        return new PaperView(
            paper.Id ?? Guid.Empty, paper.KindId ?? Guid.Empty, paper.KindName ?? string.Empty, paper.Number, PathTexts.DayOf(paper.ValidFrom),
            PathTexts.DayOf(paper.ValidUntil), paper.Note, paper.State ?? DueState.Fine, paper.FileCount ?? 0);
    }

    /// <summary>Gives a paper of a member of the staff.</summary>
    /// <param name="paper">The paper.</param>
    /// <returns>The paper as the cards show it.</returns>
    public static PaperView Of(StaffPaperItem paper)
    {
        ArgumentNullException.ThrowIfNull(paper);

        return new PaperView(
            paper.Id ?? Guid.Empty, paper.KindId ?? Guid.Empty, paper.KindName ?? string.Empty, paper.Number, PathTexts.DayOf(paper.ValidFrom),
            PathTexts.DayOf(paper.ValidUntil), paper.Note, paper.State ?? DueState.Fine, paper.FileCount ?? 0);
    }
}

/// <summary>The words of the papers with a term in the lists and the cards.</summary>
public static class Papers
{
    /// <summary>Gives the class of the tone of a term: an ended one stands out, one that ends soon warns.</summary>
    /// <param name="state">How close the end is.</param>
    /// <returns>The class, or nothing for a term with time to spare.</returns>
    public static string ToneOf(DueState? state) => state switch
    {
        DueState.Overdue => "danger",
        DueState.Soon => "warning",
        _ => string.Empty
    };

    /// <summary>Gives the term of a paper for its badge, such as "until 21 January · 8 days".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="paper">The paper.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The words of the badge.</returns>
    public static string TermOf(this IStringLocalizer<WebTexts> L, PaperView paper, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(paper);

        if (paper.ValidUntil is not { } until)
            return L["Papers.NoTerm"];

        var day = Days.Of(until, today);

        return paper.State switch
        {
            DueState.Overdue => string.Format(CultureInfo.CurrentCulture, L["Papers.Ended"], day),
            DueState.Soon when until == today => L["Papers.UntilToday"],
            DueState.Soon => string.Format(
                CultureInfo.CurrentCulture, L["Papers.UntilSoon"], day, L.Days(until.DayNumber - today.DayNumber)),
            _ => string.Format(CultureInfo.CurrentCulture, L["Papers.Until"], day)
        };
    }

    /// <summary>Gives what a list writes about the most urgent paper, such as "Insurance until 21 January".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="paper">The paper.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The line.</returns>
    public static string PaperLine(this IStringLocalizer<WebTexts> L, PaperView paper, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(paper);
        var text = paper.State == DueState.Overdue ? L["Papers.LineEnded"] : L["Papers.LineUntil"];

        return string.Format(
            CultureInfo.CurrentCulture, text, paper.KindName, paper.ValidUntil is { } until ? Days.Of(until, today) : string.Empty);
    }
}
