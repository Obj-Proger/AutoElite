namespace AutoElite.Mobile.Pages;

/// <summary>A student to transfer to another group, opened from the card of the student.</summary>
public partial class TransferPage : ContentPage
{
    private readonly TransferViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="TransferPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public TransferPage(TransferViewModel viewModel)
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
