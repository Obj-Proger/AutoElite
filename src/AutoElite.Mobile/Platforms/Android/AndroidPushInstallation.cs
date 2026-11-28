using Android.Gms.Extensions;
using AutoElite.Mobile.Session;
using Firebase;
using Firebase.Installations;
using Firebase.Messaging;

namespace AutoElite.Mobile;

/// <summary>
/// The installation of the application in Firebase Cloud Messaging, known by its Firebase installation ID, which
/// replaces the registration tokens Firebase deprecated. Since Android 13 the user allows notifications first; the
/// installation is registered even when they do not, so that allowing them later in the settings is enough. Without the
/// configuration of a Firebase project in the application there is no installation.
/// </summary>
internal sealed class AndroidPushInstallation : IPushInstallation
{
    /// <inheritdoc />
    public async Task<string?> RegisterAsync(CancellationToken cancellationToken)
    {
        if (FirebaseApp.InitializeApp(global::Android.App.Application.Context) is null)
            return null;

        await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.PostNotifications>());
        await FirebaseMessaging.Instance.Register().AsAsync();
        var installationId = await FirebaseInstallations.Instance.GetId().AsAsync<Java.Lang.String>();

        return installationId?.ToString();
    }
}
