namespace AutoElite.Mobile.Pages;

/// <summary>A chat, opened from the chats page; leaving a group chat goes back to them.</summary>
public partial class ChatPage : ContentPage
{
    private readonly ChatViewModel _viewModel;
    private bool _moving;

    /// <summary>Initializes a new instance of the <see cref="ChatPage"/> class.</summary>
    /// <param name="viewModel">The state of the page.</param>
    public ChatPage(ChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _viewModel.Left += async (_, _) => await Shell.Current.GoToAsync("..");
    }

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        // Opened from the list of chats, the chat goes back beside it once the window is wide enough for both, as a
        // chat open beside the list moves to a page of its own when the window narrows.
        // The root of a tab stands as null in its stack of pages, so the list is the page of the tab's content.
        if (_moving || width < ChatsPage.WideWidth || _viewModel.Request is not { } request
            || Navigation.NavigationStack.Count != 2 || Navigation.NavigationStack[^1] != this
            || Shell.Current?.CurrentItem?.CurrentItem?.CurrentItem is not IShellContentController { Page: ChatsPage chats })
        {
            return;
        }

        _moving = true;
        Dispatcher.Dispatch(async () =>
        {
            await Shell.Current.GoToAsync("..");
            await chats.ShowBesideAsync(request);
        });
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartListening();
        await _viewModel.LoadChatAsync();
        await _viewModel.LoadAsync();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        _viewModel.StopListening();
        base.OnDisappearing();
    }
}
