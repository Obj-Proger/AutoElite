using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>A topic of the programme of a student, as a row that opens the topic.</summary>
public sealed class TopicEntry
{
    /// <summary>Gets the icon of where the student stands on the topic.</summary>
    public required string Icon { get; init; }

    /// <summary>Gets the tone of where the student stands on the topic.</summary>
    public StatusTone Tone { get; init; }

    /// <summary>Gets the title of the topic.</summary>
    public required string Title { get; init; }

    /// <summary>Gets its hours, where the student stands and whether its materials are open.</summary>
    public required string Caption { get; init; }

    /// <summary>Gets the mark beside the topic, such as «Долг», or <see langword="null"/>.</summary>
    public string? Badge { get; init; }

    /// <summary>Gets the tone of the mark.</summary>
    public StatusTone BadgeTone { get; init; }

    /// <summary>Gets a value indicating whether the topic has a mark.</summary>
    public bool HasBadge => Badge is not null;

    /// <summary>Gets the command that opens the topic.</summary>
    public required Command Open { get; init; }
}
