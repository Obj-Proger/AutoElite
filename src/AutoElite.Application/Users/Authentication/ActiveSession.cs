namespace AutoElite.Application.Users.Authentication;

/// <summary>A session that can still be renewed: its user is signed in on that device.</summary>
/// <param name="SessionId">The identifier of the session.</param>
/// <param name="DeviceName">The name of the device, if known.</param>
/// <param name="Address">The IP address the session was last renewed from, if known.</param>
/// <param name="StartedAtUtc">When the user signed in, in UTC.</param>
/// <param name="LastActiveAtUtc">When the session was last renewed, in UTC; an active client renews it every few minutes.</param>
public sealed record ActiveSession(
    Guid SessionId, string? DeviceName, string? Address, DateTime StartedAtUtc, DateTime LastActiveAtUtc);
