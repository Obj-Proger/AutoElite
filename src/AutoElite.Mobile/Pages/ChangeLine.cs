namespace AutoElite.Mobile.Pages;

/// <summary>A lesson a change of the schedule touches: the topics it had and those it gets, or a lesson added.</summary>
/// <param name="When">The day and the time of the lesson.</param>
/// <param name="Before">The topics it had, or that it is new.</param>
/// <param name="After">The topics it gets.</param>
/// <param name="IsAdded">Whether the lesson is added by the template of the group.</param>
public sealed record ChangeLine(string When, string Before, string After, bool IsAdded)
{
    /// <summary>Gets the icon of the line: a new lesson or one whose topics move on.</summary>
    public string Icon => IsAdded ? "plus" : "arrow-right-left";
}
