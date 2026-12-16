namespace AutoElite.Mobile.Pages;

/// <summary>The setup of the sign-in code on this phone.</summary>
public partial class TwoFactorSetupPage : ContentPage
{
    private readonly TwoFactorSetupViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="TwoFactorSetupPage"/> class.</summary>
    /// <param name="viewModel">The setup.</param>
    public TwoFactorSetupPage(TwoFactorSetupViewModel viewModel)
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
    /// <remarks>A user the school requires the code of cannot leave the setup but by signing out.</remarks>
    protected override bool OnBackButtonPressed() => _viewModel.IsRequired || base.OnBackButtonPressed();

    // The caption beside the box turns it too, as a small box alone is hard to hit.
    private void OnKeptTapped(object? sender, TappedEventArgs e) => _viewModel.AreCodesKept = !_viewModel.AreCodesKept;
}
