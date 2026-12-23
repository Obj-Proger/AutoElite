namespace AutoElite.Mobile.Pages;

/// <summary>A group a student may be transferred to.</summary>
/// <param name="groupId">The group.</param>
/// <param name="title">Its name and branch.</param>
/// <param name="details">Its members out of its seats.</param>
/// <param name="choose">The command that chooses it.</param>
public sealed class GroupChoice(Guid groupId, string title, string details, Command choose) : ViewModel
{
    /// <summary>Gets the group.</summary>
    public Guid GroupId { get; } = groupId;

    /// <summary>Gets its name and branch.</summary>
    public string Title { get; } = title;

    /// <summary>Gets its members out of its seats.</summary>
    public string Details { get; } = details;

    /// <summary>Gets the command that chooses it.</summary>
    public Command Choose { get; } = choose;

    /// <summary>Gets or sets a value indicating whether it is chosen.</summary>
    public bool IsChosen
    {
        get;
        set => SetProperty(ref field, value);
    }
}
