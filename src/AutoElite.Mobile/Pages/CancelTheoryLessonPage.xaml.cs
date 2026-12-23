namespace AutoElite.Mobile.Pages;

/// <summary>A theory lesson to cancel, opened from its card on the schedule or the home page.</summary>
public partial class CancelTheoryLessonPage : ContentPage
{
    private readonly CancelTheoryLessonViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="CancelTheoryLessonPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public CancelTheoryLessonPage(CancelTheoryLessonViewModel viewModel)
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
