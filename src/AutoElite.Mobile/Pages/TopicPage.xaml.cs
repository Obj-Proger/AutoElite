namespace AutoElite.Mobile.Pages;

/// <summary>A topic of the programme of a student, opened from their studies.</summary>
public partial class TopicPage : ContentPage
{
    private readonly TopicViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="TopicPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public TopicPage(TopicViewModel viewModel)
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
