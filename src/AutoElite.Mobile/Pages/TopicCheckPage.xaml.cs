namespace AutoElite.Mobile.Pages;

/// <summary>The test on a topic a student makes up on their own, opened from the topic.</summary>
public partial class TopicCheckPage : ContentPage
{
    private readonly TopicCheckViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="TopicCheckPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public TopicCheckPage(TopicCheckViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.StartAsync();
    }
}
