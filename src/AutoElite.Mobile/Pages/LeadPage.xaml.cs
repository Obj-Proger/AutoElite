namespace AutoElite.Mobile.Pages;

/// <summary>A lead for a manager, opened over the leads.</summary>
public partial class LeadPage : ContentPage
{
    private readonly LeadViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="LeadPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public LeadPage(LeadViewModel viewModel)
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
    protected override bool OnBackButtonPressed()
    {
        // The back button closes the panel of the next contact before it leaves the lead.
        if (!_viewModel.IsPlanning)
            return base.OnBackButtonPressed();

        _viewModel.ClosePlanCommand.Execute(null);

        return true;
    }

    // The tile of a note brings the field of a new note into use.
    private void OnNoteTapped(object? sender, TappedEventArgs args) => NoteEditor.Focus();
}
