namespace AutoElite.Mobile.Pages;

/// <summary>The practice, a section of the settings of the school.</summary>
public partial class PracticeSettingsPage : ContentPage
{
    private readonly PracticeSettingsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="PracticeSettingsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public PracticeSettingsPage(PracticeSettingsViewModel viewModel)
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
