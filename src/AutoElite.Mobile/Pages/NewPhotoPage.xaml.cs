namespace AutoElite.Mobile.Pages;

/// <summary>The photo of the profile cut from a picture the user chose, opened from the profile.</summary>
public partial class NewPhotoPage : ContentPage
{
    // The buttons beside the slider zoom by a quarter of the way between the least and the most zoom.
    private const double ZoomStep = 0.25;

    private readonly NewPhotoViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="NewPhotoPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public NewPhotoPage(NewPhotoViewModel viewModel)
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

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.Release();
        base.OnDisappearing();
    }

    private void OnZoomOut(object? sender, TappedEventArgs args) => Cropper.ZoomLevel -= ZoomStep;

    private void OnZoomIn(object? sender, TappedEventArgs args) => Cropper.ZoomLevel += ZoomStep;
}
