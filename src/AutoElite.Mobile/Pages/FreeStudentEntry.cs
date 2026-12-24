namespace AutoElite.Mobile.Pages;

/// <summary>A student without an instructor, whom a driving instructor can take.</summary>
public sealed class FreeStudentEntry
{
    /// <summary>Gets the full name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the profile photo, if any.</summary>
    public Guid? PhotoId { get; init; }

    /// <summary>Gets the category, the gearbox and the hours driven.</summary>
    public required string Details { get; init; }

    /// <summary>Gets the command that takes the student.</summary>
    public required Command TakeCommand { get; init; }
}
