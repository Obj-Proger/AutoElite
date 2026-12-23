using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>A lesson of another group on a topic the student missed, which they may come to as a guest.</summary>
public sealed class GuestLessonEntry
{
    /// <summary>Gets the group, the time, the place and the free seats.</summary>
    public required string Details { get; init; }

    /// <summary>Gets a value indicating whether the student signed up.</summary>
    public bool IsRegistered { get; init; }

    /// <summary>Gets the text of the button: sign up or give up.</summary>
    public required string Action { get; init; }

    /// <summary>Gets the command that signs the student up or takes the sign-up back.</summary>
    public required Command Command { get; init; }
}

/// <summary>A material of a topic: a file, a link, a video or an article read in place.</summary>
public sealed class MaterialEntry : ViewModel
{
    /// <summary>Gets the icon of the kind of material.</summary>
    public required string Icon { get; init; }

    /// <summary>Gets the title of the material.</summary>
    public required string Title { get; init; }

    /// <summary>Gets what the material is and how long it takes.</summary>
    public required string Caption { get; init; }

    /// <summary>Gets the text of an article, or <see langword="null"/> for another kind.</summary>
    public string? Body { get; init; }

    /// <summary>Gets or sets a value indicating whether the text of an article is shown.</summary>
    public bool IsExpanded
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the command that opens the material or shows the text of an article.</summary>
    public Command? Open { get; set; }
}

/// <summary>A lesson of the student on a topic, with whether they came.</summary>
public sealed class TopicLessonEntry
{
    /// <summary>Gets the day and the time of the lesson.</summary>
    public required string Time { get; init; }

    /// <summary>Gets the parts of topics the lesson covers and whether the student comes as a guest.</summary>
    public required string Details { get; init; }

    /// <summary>Gets whether the student came, or <see langword="null"/> before the mark.</summary>
    public string? Mark { get; init; }

    /// <summary>Gets the tone of the mark.</summary>
    public StatusTone MarkTone { get; init; }

    /// <summary>Gets a value indicating whether the lesson has a mark.</summary>
    public bool HasMark => Mark is not null;

    /// <summary>Gets the command that joins an online lesson, or <see langword="null"/>.</summary>
    public Command? Join { get; init; }

    /// <summary>Gets a value indicating whether the lesson can be joined online.</summary>
    public bool CanJoin => Join is not null;
}
