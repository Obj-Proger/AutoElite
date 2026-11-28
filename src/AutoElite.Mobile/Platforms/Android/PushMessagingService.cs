using Android.App;
using AutoElite.Mobile.Session;
using Firebase.Messaging;

namespace AutoElite.Mobile;

/// <summary>
/// Learns when Firebase Cloud Messaging registers the installation again, after it changes or is refreshed. The
/// notifications themselves are shown by the system while the application is in the background; in the foreground the
/// hub of the API updates the bell instead.
/// </summary>
[Service(Exported = false)]
[IntentFilter(new[] { "com.google.firebase.MESSAGING_EVENT" })]
public sealed class PushMessagingService : FirebaseMessagingService
{
    /// <inheritdoc />
    public override void OnRegistered(string installationId)
    {
        base.OnRegistered(installationId);
        PushRegistration.OnRegistered(installationId);
    }
}
