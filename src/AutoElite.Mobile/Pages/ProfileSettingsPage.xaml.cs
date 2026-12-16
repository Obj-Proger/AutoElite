namespace AutoElite.Mobile.Pages;

/// <summary>The profile of the school, a section of its settings.</summary>
public partial class ProfileSettingsPage : ContentPage
{
    private readonly ProfileSettingsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="ProfileSettingsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public ProfileSettingsPage(ProfileSettingsViewModel viewModel)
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
