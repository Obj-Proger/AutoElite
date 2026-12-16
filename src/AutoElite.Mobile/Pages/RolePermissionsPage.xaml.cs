namespace AutoElite.Mobile.Pages;

/// <summary>What each role may do, a section of the settings of the school.</summary>
public partial class RolePermissionsPage : ContentPage
{
    private readonly RolePermissionsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="RolePermissionsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public RolePermissionsPage(RolePermissionsViewModel viewModel)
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
