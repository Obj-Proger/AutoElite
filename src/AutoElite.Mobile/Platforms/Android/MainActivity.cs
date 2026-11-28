using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AutoElite.Mobile.Session;

namespace AutoElite.Mobile;

/// <summary>
/// The activity of the application on Android, which hosts its pages. A tapped push notification starts it, or brings
/// it back, with the kind of the notification among the extras of the intent, and the page of what it is about opens.
/// </summary>
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    // The extra with the kind of the notification, which the API sends among the data of a push notification.
    private const string TypeExtra = "type";

    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (savedInstanceState is null)
            PushRegistration.OnTapped(Intent?.GetStringExtra(TypeExtra), isRunning: false);
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        PushRegistration.OnTapped(intent?.GetStringExtra(TypeExtra), isRunning: true);
    }
}
