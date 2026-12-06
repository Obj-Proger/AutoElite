using System.Windows.Input;

namespace AutoElite.Mobile.Pages;

/// <summary>Something the user can do with a lesson, shown as a button on its card.</summary>
/// <param name="Text">The text of the button.</param>
/// <param name="Command">What the button does.</param>
/// <param name="IsMain">
/// Whether it is what the user does with the lesson now, such as completing it, marking the attendance or, before a
/// theory lesson, moving it, which a highlighted card shows as its main button; cancelling, for one, is not.
/// </param>
public sealed record EntryAction(string Text, ICommand Command, bool IsMain = false);
