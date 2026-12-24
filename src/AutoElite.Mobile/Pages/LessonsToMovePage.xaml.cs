namespace AutoElite.Mobile.Pages;

/// <summary>The booked driving lessons that need another car, instructor or time.</summary>
public partial class LessonsToMovePage : ContentPage
{
    private readonly LessonsToMoveViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="LessonsToMovePage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public LessonsToMovePage(LessonsToMoveViewModel viewModel)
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
