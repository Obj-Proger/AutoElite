namespace AutoElite.Mobile.Pages;

/// <summary>Signing in to the school.</summary>
public partial class SignInPage : ContentPage
{
    private readonly SignInViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="SignInPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public SignInPage(SignInViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Refresh();
    }

    // The caption beside the box turns it too, as a small box alone is hard to hit.
    private void OnRememberTapped(object? sender, TappedEventArgs e) =>
        _viewModel.RememberDevice = !_viewModel.RememberDevice;
}
