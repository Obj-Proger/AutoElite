namespace AutoElite.Mobile.Pages;

/// <summary>A day with free windows on the page of booking.</summary>
/// <param name="Title">The day, such as "Fri 15 January".</param>
/// <param name="Windows">The windows of the day by their start.</param>
public sealed record SlotDay(string Title, IReadOnlyList<WindowTile> Windows);

/// <summary>A free window to choose on the page of booking.</summary>
public sealed class WindowTile : ViewModel
{
    /// <summary>Gets the slot.</summary>
    public required Guid SlotId { get; init; }

    /// <summary>Gets the start of the lesson.</summary>
    public required DateTimeOffset Start { get; init; }

    /// <summary>Gets the times of the lesson.</summary>
    public required string Time { get; init; }

    /// <summary>Gets the instructor, when the windows of several are shown, or <see langword="null"/>.</summary>
    public string? Instructor { get; init; }

    /// <summary>Gets a value indicating whether the instructor is named.</summary>
    public bool HasInstructor => Instructor is not null;

    /// <summary>Gets where the lesson starts.</summary>
    public required string Place { get; init; }

    /// <summary>Gets the command that chooses the window.</summary>
    public required Command ChooseCommand { get; init; }

    /// <summary>Gets or sets a value indicating whether the window is chosen.</summary>
    public bool IsChosen
    {
        get;
        set => SetProperty(ref field, value);
    }
}
