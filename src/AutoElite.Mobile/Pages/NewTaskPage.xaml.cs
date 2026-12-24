namespace AutoElite.Mobile.Pages;

/// <summary>A new task for the user or, from the office, for somebody else.</summary>
public partial class NewTaskPage : ContentPage
{
    private readonly NewTaskViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="NewTaskPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public NewTaskPage(NewTaskViewModel viewModel)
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
