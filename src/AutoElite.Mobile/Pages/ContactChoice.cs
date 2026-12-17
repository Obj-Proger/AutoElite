namespace AutoElite.Mobile.Pages;

/// <summary>A quick choice of when to contact the person of a lead next, such as «Tomorrow at 10:00».</summary>
public sealed class ContactChoice : ViewModel
{
    /// <summary>Gets the name of the choice.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the local time the choice stands for.</summary>
    public required DateTime At { get; init; }

    /// <summary>Gets the command that plans the contact at the time of the choice.</summary>
    public required Command ChooseCommand { get; init; }

    /// <summary>Gets a value indicating whether the planned time is that of the choice.</summary>
    public bool IsChosen
    {
        get;
        set => SetProperty(ref field, value);
    }
}
