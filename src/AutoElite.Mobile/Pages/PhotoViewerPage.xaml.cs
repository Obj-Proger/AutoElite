namespace AutoElite.Mobile.Pages;

/// <summary>The profile photo of a person shown whole, opened from their avatar.</summary>
public partial class PhotoViewerPage : ContentPage
{
    private readonly PhotoViewerViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="PhotoViewerPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public PhotoViewerPage(PhotoViewerViewModel viewModel)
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
