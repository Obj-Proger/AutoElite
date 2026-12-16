namespace AutoElite.Mobile.Pages;

/// <summary>The contract and money, a section of the settings of the school.</summary>
public partial class MoneySettingsPage : ContentPage
{
    private readonly MoneySettingsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="MoneySettingsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public MoneySettingsPage(MoneySettingsViewModel viewModel)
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
