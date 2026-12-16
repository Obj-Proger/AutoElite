namespace AutoElite.Application.Users.Sessions;

/// <summary>A device the user is signed in on, as the list of sessions shows it.</summary>
/// <param name="Id">The identifier of the session.</param>
/// <param name="DeviceName">The name of the device, such as «Chrome · Windows» or the model of the phone, if known.</param>
/// <param name="Address">The IP address the session was last renewed from, if known.</param>
/// <param name="StartedAtUtc">When the user signed in on the device, in UTC.</param>
/// <param name="LastActiveAtUtc">When the device last renewed the session, in UTC.</param>
/// <param name="IsCurrent">Whether this is the session the request comes from: this device.</param>
public sealed record SessionDetails(
    Guid Id, string? DeviceName, string? Address, DateTime StartedAtUtc, DateTime LastActiveAtUtc, bool IsCurrent);
