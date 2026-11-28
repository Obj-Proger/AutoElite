using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Authentication;
using AutoElite.Mobile.Pages;

namespace AutoElite.Mobile.Session;

/// <summary>
/// The push notifications of the signed-in user on the device. Once per run of the application, after the user is
/// signed in, the installation of the application is registered with the push service and at the API, and again
/// whenever the push service registers it anew; signing out unregisters it at the API first, so that the next user of
/// the device gets no notification of the previous one. A tapped notification opens the page of what it is about, at
/// once when the application runs, or once the home page appears when the notification started it. Push notifications
/// are best effort: any failure leaves the notifications in the application.
/// </summary>
/// <param name="sessions">The session of the signed-in user.</param>
/// <param name="createApi">Creates the client of the API.</param>
/// <param name="installation">The installation of the application in the push service.</param>
public sealed class PushRegistration(AuthSessionManager sessions, Func<AutoEliteApiClient> createApi, IPushInstallation installation)
{
    // The installation last registered at the API, which signing out unregisters.
    private const string InstallationKey = "push.installation";

    // The kind of the notification that started the application, until the home page opens it.
    private static string? _opening;

    private bool _isRegistered;

    /// <summary>Registers the installation, once per run of the application, when the user is signed in.</summary>
    /// <returns>A task that completes when the device is registered or registering failed.</returns>
    public async Task RegisterAsync()
    {
        if (_isRegistered)
            return;

        try
        {
            var installationId = await installation.RegisterAsync(CancellationToken.None);
            if (!string.IsNullOrEmpty(installationId))
                _isRegistered = await SendAsync(installationId);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Tried again the next time the application starts.
        }
    }

    /// <summary>
    /// Unregisters the installation at the API before the user signs out; without a network the API keeps it until the
    /// next user signs in on the device.
    /// </summary>
    /// <returns>A task that completes when the device is unregistered or unregistering failed.</returns>
    public async Task UnregisterAsync()
    {
        _isRegistered = false;
        var installationId = Preferences.Default.Get<string?>(InstallationKey, null);
        if (string.IsNullOrEmpty(installationId))
            return;

        Preferences.Default.Remove(InstallationKey);
        try
        {
            await createApi().Api.V1.PushDevices.Unregister.PostAsync(
                new UnregisterPushDeviceCommand { InstallationId = installationId });
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The device stays registered at the API; the next user who signs in on it takes it over.
        }
    }

    /// <summary>Registers the installation at the API when the push service registers it anew, from the service of the platform.</summary>
    /// <param name="installationId">The identifier of the installation in the push service.</param>
    public static void OnRegistered(string installationId) =>
        _ = Task.Run(async () =>
        {
            if (IPlatformApplication.Current?.Services.GetService<PushRegistration>() is not { } registration)
                return;

            try
            {
                await registration.SendAsync(installationId);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // Registered the next time the application starts.
            }
        });

    /// <summary>Opens what a tapped notification is about, from the activity of the platform.</summary>
    /// <param name="type">The kind of the notification, as the API names it.</param>
    /// <param name="isRunning">Whether the application was already running, so that the page opens at once.</param>
    public static void OnTapped(string? type, bool isRunning)
    {
        if (string.IsNullOrEmpty(type))
            return;

        if (!isRunning)
        {
            Interlocked.Exchange(ref _opening, type);

            return;
        }

        MainThread.BeginInvokeOnMainThread(async () => await OpenAsync(type));
    }

    /// <summary>Opens what the notification that started the application is about, once, when the home page appears.</summary>
    /// <returns>A task that completes when the page is open.</returns>
    public static Task OpenPendingAsync() =>
        Interlocked.Exchange(ref _opening, null) is { } type ? OpenAsync(type) : Task.CompletedTask;

    private static Task OpenAsync(string type) =>
        Enum.TryParse<NotificationType>(type, out var kind) ? NotificationsViewModel.OpenSubjectAsync(kind) : Task.CompletedTask;

    // Registers the installation for the signed-in user and keeps it, to unregister it when they sign out.
    private async Task<bool> SendAsync(string installationId)
    {
        if (!await sessions.IsSignedInAsync(CancellationToken.None))
            return false;

        await createApi().Api.V1.PushDevices.PostAsync(
            new RegisterPushDeviceCommand { InstallationId = installationId, Platform = PushPlatform.Android });
        Preferences.Default.Set(InstallationKey, installationId);

        return true;
    }
}
