using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>The texts, icons and tones of the theory in academic hours that more than one page shows.</summary>
internal static class TheoryTexts
{
    /// <summary>Gives a number of academic hours, such as «16 ак. ч».</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The hours with their unit.</returns>
    public static string Hours(int? hours) => AppTexts.Format("MyTheory.Hours", hours ?? 0);

    /// <summary>Gives a part of a topic a lesson covers, such as «Дорожные знаки · 3–4 из 17».</summary>
    /// <param name="part">The part.</param>
    /// <returns>The part.</returns>
    public static string Part(LessonPartItem part)
    {
        ArgumentNullException.ThrowIfNull(part);

        return part.FirstHour == part.LastHour
            ? AppTexts.Format("Programme.PartOne", part.Title, part.FirstHour, part.TopicHours)
            : AppTexts.Format("Programme.Part", part.Title, part.FirstHour, part.LastHour, part.TopicHours);
    }

    /// <summary>Gives the parts of topics a lesson covers, one after another.</summary>
    /// <param name="parts">The parts.</param>
    /// <returns>The parts joined by «+».</returns>
    public static string Parts(IEnumerable<LessonPartItem>? parts) => string.Join(" + ", (parts ?? []).Select(Part));

    /// <summary>Gives the topics of a lesson, from its parts when it has them, else from its single topic.</summary>
    /// <param name="titles">The titles of the topics of the lesson.</param>
    /// <param name="title">The title of its single topic, from before lessons had parts.</param>
    /// <returns>The topics joined by «+».</returns>
    public static string Topics(IEnumerable<string>? titles, string? title)
    {
        var list = (titles ?? []).Where(item => !string.IsNullOrWhiteSpace(item)).ToList();

        return list.Count > 0 ? string.Join(" + ", list) : title ?? string.Empty;
    }

    /// <summary>Gives the name of where a student stands on a topic.</summary>
    /// <param name="state">Where the student stands.</param>
    /// <returns>The name.</returns>
    public static string StateName(TopicState? state) => state switch
    {
        TopicState.Attended => AppTexts.Get("MyTheory.Attended"),
        TopicState.Credited => AppTexts.Get("MyTheory.Counted"),
        TopicState.Missed => AppTexts.Get("MyTheory.Missed"),
        TopicState.InProgress => AppTexts.Get("MyTheory.InProgress"),
        _ => AppTexts.Get("MyTheory.Ahead")
    };

    /// <summary>Gives the tone of where a student stands on a topic.</summary>
    /// <param name="topic">The topic.</param>
    /// <returns>The tone.</returns>
    public static StatusTone ToneOf(ProgrammeTopicItem topic)
    {
        ArgumentNullException.ThrowIfNull(topic);

        return topic.State switch
        {
            TopicState.Attended or TopicState.Credited => StatusTone.Success,
            TopicState.Missed => StatusTone.Danger,
            TopicState.InProgress => StatusTone.Accent,
            _ => topic.MaterialsOpen == true ? StatusTone.Accent : StatusTone.Neutral
        };
    }

    /// <summary>Gives the icon of where a student stands on a topic.</summary>
    /// <param name="topic">The topic.</param>
    /// <returns>The name of the icon.</returns>
    public static string IconOf(ProgrammeTopicItem topic)
    {
        ArgumentNullException.ThrowIfNull(topic);

        return topic.State switch
        {
            TopicState.Attended => "check",
            TopicState.Credited => "book-open",
            TopicState.Missed => "circle-x",
            _ => topic.MaterialsOpen == true ? "lock-open" : "lock"
        };
    }

    /// <summary>Gives the line under a topic of the programme: its hours, where the student stands and its materials.</summary>
    /// <param name="topic">The topic.</param>
    /// <returns>The line.</returns>
    public static string CaptionOf(ProgrammeTopicItem topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        var state = topic.State switch
        {
            TopicState.Attended => AppTexts.Get("MyTheory.StateAttended"),
            TopicState.Credited => AppTexts.Format("MyTheory.StateCredited", CreditName(topic.Credit)),
            TopicState.Missed => AppTexts.Format("MyTheory.StateMissed", Hours(topic.MissedHours)),
            TopicState.InProgress => AppTexts.Format("MyTheory.StateInProgress", topic.AttendedHours ?? 0, topic.Hours ?? 0),
            _ => topic.NextLessonUtc is { } next
                ? AppTexts.Format("MyTheory.StateFrom", next.ToLocalTime().ToString("ddd d MMM", CultureInfo.CurrentCulture))
                : null
        };
        var materials = topic.State is TopicState.Ahead or TopicState.InProgress && topic.MaterialCount is > 0
            ? topic.MaterialsOpen == true ? AppTexts.Get("MyTheory.MaterialsOpen") : AppTexts.Get("MyTheory.MaterialsClosed")
            : null;

        return LessonTexts.DetailsOf(Hours(topic.Hours), state, materials);
    }

    /// <summary>Gives the name of a way a missed topic was made up.</summary>
    /// <param name="kind">The way.</param>
    /// <returns>The name.</returns>
    public static string CreditName(TopicCreditKind? kind) =>
        kind == TopicCreditKind.SelfStudy ? AppTexts.Get("MyTheory.CreditSelfStudy") : AppTexts.Get("MyTheory.CreditIndividual");

    /// <summary>Gives the icon of a kind of material.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The name of the icon.</returns>
    public static string KindIcon(MaterialKind? kind) => kind switch
    {
        MaterialKind.Link => "external-link",
        MaterialKind.Video => "video",
        MaterialKind.Article => "align-left",
        _ => "paperclip"
    };

    /// <summary>Gives what a material is and how long it takes, such as «Видео · 18 мин» or «Файл · 1,2 МБ».</summary>
    /// <param name="material">The material.</param>
    /// <returns>The line under the title of the material.</returns>
    public static string MaterialCaption(TopicMaterialItem material)
    {
        ArgumentNullException.ThrowIfNull(material);
        var kind = material.Kind switch
        {
            MaterialKind.Link => AppTexts.Get("Material.Link"),
            MaterialKind.Video => AppTexts.Get("Material.Video"),
            MaterialKind.Article => AppTexts.Get("Material.Article"),
            _ => AppTexts.Get("Material.File")
        };
        var detail = material.Kind switch
        {
            MaterialKind.File when material.FileSizeBytes is { } bytes => FileSizes.Of(bytes),
            MaterialKind.Link when Uri.TryCreate(material.Url, UriKind.Absolute, out var link) => link.Host,
            MaterialKind.Video when material.Minutes is { } minutes => AppTexts.Format("Material.Minutes", minutes),
            MaterialKind.Article when material.Minutes is { } minutes => AppTexts.Format("Material.ReadingMinutes", minutes),
            _ => null
        };

        return LessonTexts.DetailsOf(kind, detail);
    }

    /// <summary>Gives how many right answers a test asks for.</summary>
    /// <param name="questions">The number of questions.</param>
    /// <param name="passPercent">The share of right answers to pass, in percent.</param>
    /// <returns>The right answers needed.</returns>
    public static int Needed(int questions, int? passPercent) => (int)Math.Ceiling(questions * (passPercent ?? 80) / 100d);
}
