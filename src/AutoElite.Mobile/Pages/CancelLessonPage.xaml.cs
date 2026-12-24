namespace AutoElite.Mobile.Pages;

/// <summary>Cancelling the booking of a driving lesson, opened from its card.</summary>
public partial class CancelLessonPage : ContentPage
{
    private readonly CancelLessonViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="CancelLessonPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public CancelLessonPage(CancelLessonViewModel viewModel)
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
