namespace AutoElite.Mobile.Pages;

/// <summary>The signature agreement offered after signing in.</summary>
public partial class AgreementPage : ContentPage
{
    private readonly AgreementViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="AgreementPage"/> class.</summary>
    /// <param name="viewModel">The agreement.</param>
    public AgreementPage(AgreementViewModel viewModel)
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
