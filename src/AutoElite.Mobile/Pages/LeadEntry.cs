using System.Windows.Input;

namespace AutoElite.Mobile.Pages;

/// <summary>A lead in the list of a manager.</summary>
public sealed class LeadEntry
{
    /// <summary>Gets the name the person gave.</summary>
    public required string Name { get; init; }

    /// <summary>Gets how to reach the person.</summary>
    public required string Contacts { get; init; }

    /// <summary>
    /// Gets the line under the name: where the lead came from, the licence category wanted and when it arrived, or, in the
    /// list of today, what the planned contact is about.
    /// </summary>
    public required string Details { get; init; }

    /// <summary>Gets the time of the planned contact, at the right, or <see langword="null"/> outside the list of today.</summary>
    public string? Time { get; init; }

    /// <summary>Gets a value indicating whether the planned contact is overdue, which shows its time in red.</summary>
    public bool IsOverdue { get; init; }

    /// <summary>Gets a value indicating whether the lead shows the time of its contact.</summary>
    public bool HasTime => Time is not null;

    /// <summary>Gets a value indicating whether the lead shows the chevron, when it has no time to show.</summary>
    public bool ShowsChevron => Time is null;

    /// <summary>Gets the command that opens the lead.</summary>
    public required ICommand OpenCommand { get; init; }
}
