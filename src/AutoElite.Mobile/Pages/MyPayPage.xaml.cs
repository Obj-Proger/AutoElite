namespace AutoElite.Mobile.Pages;

/// <summary>The hours and the pay of the user for a month.</summary>
public partial class MyPayPage : ContentPage
{
    private readonly MyPayViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="MyPayPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public MyPayPage(MyPayViewModel viewModel)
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
