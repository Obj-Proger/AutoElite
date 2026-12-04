namespace AutoElite.Mobile.Pages;

/// <summary>The notifications of the user, opened from the bell above every tab.</summary>
public partial class NotificationsPage : ContentPage
{
    // The width under which marking all read goes under the choice, as beside it the choice would cut its captions.
    private const double StackedWidth = 520;

    private readonly NotificationsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="NotificationsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public NotificationsPage(NotificationsViewModel viewModel)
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

    // Puts marking all read beside the choice of the notifications, at the end of the row, or under it on a narrow window.
    private void OnHeaderSizeChanged(object? sender, EventArgs e)
    {
        var stacked = Header.Width < StackedWidth;
        Grid.SetRow(ReadAll, stacked ? 1 : 0);
        Grid.SetColumn(ReadAll, stacked ? 0 : 1);
        Grid.SetColumnSpan(Choice, stacked ? 2 : 1);
        ReadAll.HorizontalOptions = stacked ? LayoutOptions.End : LayoutOptions.Fill;
        ReadAll.Margin = stacked ? new Thickness(0, 8, 0, 0) : new Thickness(0);
    }
}
