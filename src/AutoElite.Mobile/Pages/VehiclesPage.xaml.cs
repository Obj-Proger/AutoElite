namespace AutoElite.Mobile.Pages;

/// <summary>The cars of the school as cards: where they are, whose they are and what their papers and services need.</summary>
public partial class VehiclesPage : ContentPage
{
    private readonly VehiclesViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="VehiclesPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public VehiclesPage(VehiclesViewModel viewModel)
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
