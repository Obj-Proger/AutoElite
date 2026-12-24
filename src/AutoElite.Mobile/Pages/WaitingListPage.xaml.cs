namespace AutoElite.Mobile.Pages;

/// <summary>What a student on the waiting list waits for.</summary>
public partial class WaitingListPage : ContentPage
{
    private readonly WaitingListViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="WaitingListPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public WaitingListPage(WaitingListViewModel viewModel)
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
