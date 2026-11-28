namespace AutoElite.Application.Notifications.UnregisterPushDevice;

/// <summary>
/// Stops the push notifications of the signed-in user on a device, as the application does when the user signs out
/// there. An installation that is not theirs, or not registered, is left as it is, and the request still succeeds, so
/// that signing out never fails and tells nothing about the devices of others.
/// </summary>
/// <param name="InstallationId">The identifier of the installation of the application on the device in the push service.</param>
public sealed record UnregisterPushDeviceCommand(string InstallationId) : ICommand;
