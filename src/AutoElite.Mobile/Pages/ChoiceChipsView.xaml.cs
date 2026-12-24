namespace AutoElite.Mobile.Pages;

/// <summary>Choices as chips that wrap to the next line, one of them chosen, each with how many entries it has, if known.</summary>
public partial class ChoiceChipsView : ContentView
{
    /// <summary>The choices.</summary>
    public static readonly BindableProperty ChoicesProperty = BindableProperty.Create(
        nameof(Choices), typeof(IReadOnlyList<ChoiceEntry>), typeof(ChoiceChipsView));

    /// <summary>Initializes a new instance of the <see cref="ChoiceChipsView"/> class.</summary>
    public ChoiceChipsView() => InitializeComponent();

    /// <summary>Gets or sets the choices.</summary>
    public IReadOnlyList<ChoiceEntry>? Choices
    {
        get => (IReadOnlyList<ChoiceEntry>?)GetValue(ChoicesProperty);
        set => SetValue(ChoicesProperty, value);
    }
}
