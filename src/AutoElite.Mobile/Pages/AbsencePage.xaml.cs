namespace AutoElite.Mobile.Pages;

/// <summary>Asking for a vacation, telling about a sick leave, and the earlier absences of the user.</summary>
public partial class AbsencePage : ContentPage
{
    private readonly AbsenceViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="AbsencePage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public AbsencePage(AbsenceViewModel viewModel)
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
