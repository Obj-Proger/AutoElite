using System.Windows.Input;
using AutoElite.Mobile.Controls;

namespace AutoElite.Mobile.Pages;

/// <summary>An absence of the user in the list of their absences.</summary>
/// <param name="Title">Why the user is away and when.</param>
/// <param name="Details">The comment, the note of the decision and who takes over, or empty.</param>
/// <param name="Status">Whether it waits for a decision or is in force.</param>
/// <param name="Tone">The tone of <paramref name="Status"/>.</param>
/// <param name="CancelCommand">The command that calls it off, or <see langword="null"/> when it cannot be.</param>
/// <param name="HasLine">Whether a line stands above, between it and the one before.</param>
public sealed record AbsenceEntry(
    string Title, string Details, string Status, StatusTone Tone, ICommand? CancelCommand, bool HasLine)
{
    /// <summary>Gets a value indicating whether there are details to show.</summary>
    public bool HasDetails => Details.Length > 0;

    /// <summary>Gets a value indicating whether the absence can be called off.</summary>
    public bool CanCancel => CancelCommand is not null;
}
