namespace AutoElite.Mobile.Pages;

/// <summary>The chats of the user, a tab of the shell: a list or, on a wide window, the list with the open chat next to it.</summary>
public partial class ChatsPage : ContentPage
{
    /// <summary>The width from which a chat has room next to the list.</summary>
    internal const double WideWidth = 840;

    // The width of the list next to a chat.
    private const double ListWidth = 340;

    private readonly ChatsViewModel _viewModel;

    /// <summary>Initializes a new instance of the <see cref="ChatsPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public ChatsPage(ChatsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0)
            return;

        var isWide = width >= WideWidth;
        var narrowed = _viewModel.IsWide && !isWide;
        Panes.ColumnDefinitions[0].Width = isWide ? new GridLength(ListWidth) : GridLength.Star;
        Panes.ColumnDefinitions[1].Width = isWide ? GridLength.Star : new GridLength(0);
        Pane.IsVisible = isWide;
        _viewModel.IsWide = isWide;

        // A chat open beside the list stays open on its own page, not dropped for the list, when the window narrows;
        // opened after the layout, as a page is not opened in the middle of one.
        if (narrowed && _viewModel.HasConversation && Shell.Current?.CurrentPage == this)
            Dispatcher.Dispatch(async () => await _viewModel.MoveConversationToPageAsync());
    }

    /// <summary>Shows a chat beside the list, as the window has become wide enough for both.</summary>
    /// <param name="request">The chat that was open on its own page.</param>
    /// <returns>A task that completes when the chat is shown.</returns>
    internal Task ShowBesideAsync(ChatRequest request) => _viewModel.OpenBesideAsync(request);

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartListening();
        await _viewModel.LoadAsync();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.StopListening();
        base.OnDisappearing();
    }
}
