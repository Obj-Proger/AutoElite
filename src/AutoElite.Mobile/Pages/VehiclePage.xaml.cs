namespace AutoElite.Mobile.Pages;

/// <summary>A car: its state, mileage, papers, services and journal.</summary>
public partial class VehiclePage : ContentPage
{
    private readonly VehicleViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="VehiclePage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public VehiclePage(VehicleViewModel viewModel)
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
