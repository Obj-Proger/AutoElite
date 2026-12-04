using AutoElite.Mobile.Offline;
using AutoElite.Mobile.Theming;

namespace AutoElite.Mobile;

/// <summary>
/// The application, with one window that shows the shell; it sends the actions taken without a network when it starts
/// and when it comes back to the foreground.
/// </summary>
public partial class App : Application
{
    private readonly AppShell _shell;
    private readonly SynchronizationTrigger _synchronization;

    /// <summary>Initializes a new instance of the <see cref="App"/> class.</summary>
    /// <param name="shell">The shell of the pages.</param>
    /// <param name="synchronization">Sends the actions taken without a network.</param>
    public App(AppShell shell, SynchronizationTrigger synchronization)
    {
        InitializeComponent();

        // The dark or the light colors of Noir Modern, as the user chose or as the device is.
        AppPalette.Start(this);
        _shell = shell;
        _synchronization = synchronization;
    }

    /// <inheritdoc />
    protected override void OnStart()
    {
        AppPalette.ApplyToSystemBars();
        _synchronization.Start();
    }

    /// <inheritdoc />
    protected override void OnResume() => _synchronization.Synchronize();

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(_shell) { Title = "AutoElite" };
#if WINDOWS
        SizeForDesktop(window);
#endif

        return window;
    }

#if WINDOWS
    // A desktop window opens at a size its pages are laid out for, as desktop applications do, rather than the small
    // one Windows picks: up to 1280 by 820, but no more than most of the screen, in its middle; it may not be made
    // smaller than a phone, below which no page has a layout.
    private static void SizeForDesktop(Window window)
    {
        var display = DeviceDisplay.Current.MainDisplayInfo;
        var screenWidth = display.Width / display.Density;
        var screenHeight = display.Height / display.Density;
        window.Width = Math.Min(1280, screenWidth * 0.85);
        window.Height = Math.Min(820, screenHeight * 0.85);
        window.X = (screenWidth - window.Width) / 2;
        window.Y = (screenHeight - window.Height) / 2;
        window.MinimumWidth = 360;
        window.MinimumHeight = 480;
    }
#endif
}
