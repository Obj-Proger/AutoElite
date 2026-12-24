namespace AutoElite.Mobile.Pages;

/// <summary>The choice of the own instructor of a contract.</summary>
public partial class ChooseInstructorPage : ContentPage
{
    private readonly ChooseInstructorViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="ChooseInstructorPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public ChooseInstructorPage(ChooseInstructorViewModel viewModel)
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
