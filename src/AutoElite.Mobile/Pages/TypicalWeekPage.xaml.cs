namespace AutoElite.Mobile.Pages;

/// <summary>The typical week of the signed-in driving instructor.</summary>
public partial class TypicalWeekPage : ContentPage
{
    private readonly TypicalWeekViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="TypicalWeekPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public TypicalWeekPage(TypicalWeekViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
