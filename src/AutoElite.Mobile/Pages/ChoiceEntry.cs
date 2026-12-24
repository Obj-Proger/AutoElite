namespace AutoElite.Mobile.Pages;

/// <summary>One of a few choices shown as chips or segments, such as an amount to take or a way of paying.</summary>
public sealed class ChoiceEntry : ViewModel
{
    /// <summary>Gets the name of the choice.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the command that makes this the choice.</summary>
    public required Command ChooseCommand { get; init; }

    /// <summary>Gets or sets a value indicating whether this is the choice made.</summary>
    public bool IsChosen
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets how many entries the choice has, or <see langword="null"/> to show no number.</summary>
    public string? Count
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasCount));
        }
    }

    /// <summary>Gets a value indicating whether there is a number to show.</summary>
    public bool HasCount => !string.IsNullOrEmpty(Count);
}
