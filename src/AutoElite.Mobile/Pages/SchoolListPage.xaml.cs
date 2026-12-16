namespace AutoElite.Mobile.Pages;

/// <summary>A list of the school, such as the sources of leads, opened over its settings.</summary>
public partial class SchoolListPage : ContentPage
{
    private readonly SchoolListViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="SchoolListPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public SchoolListPage(SchoolListViewModel viewModel)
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
