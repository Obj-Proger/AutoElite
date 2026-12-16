namespace AutoElite.Mobile.Pages;

/// <summary>The security of the account.</summary>
public partial class SecurityPage : ContentPage
{
    private readonly SecurityViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="SecurityPage"/> class.</summary>
    /// <param name="viewModel">The security of the account.</param>
    public SecurityPage(SecurityViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    /// <remarks>Read again each time, as the setup of the code, opened from here, changes it.</remarks>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
