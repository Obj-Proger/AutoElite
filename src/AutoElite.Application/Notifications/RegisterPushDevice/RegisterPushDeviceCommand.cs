namespace AutoElite.Application.Notifications.RegisterPushDevice;

/// <summary>
/// Registers the device of the signed-in user for push notifications, as the application does after signing in and
/// whenever the push service registers it again. An installation already registered, by this user or another one signed
/// in on the same device before, passes to this user.
/// </summary>
/// <param name="InstallationId">
/// The identifier of the installation of the application on the device in the push service (the Firebase installation ID).
/// </param>
/// <param name="Platform">The push service.</param>
public sealed record RegisterPushDeviceCommand(string InstallationId, PushPlatform Platform) : ICommand;
