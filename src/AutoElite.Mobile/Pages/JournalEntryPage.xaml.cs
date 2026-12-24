namespace AutoElite.Mobile.Pages;

/// <summary>A new entry of the journal of a car.</summary>
public partial class JournalEntryPage : ContentPage
{
    private readonly JournalEntryViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="JournalEntryPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public JournalEntryPage(JournalEntryViewModel viewModel)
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
