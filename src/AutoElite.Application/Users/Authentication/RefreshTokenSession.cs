namespace AutoElite.Application.Users.Authentication;

/// <summary>
/// The session a refresh token renews. A session starts at sign-in and lives on through its refresh tokens: each
/// renewal replaces the token and keeps the session, so the list of sessions shows one entry per signed-in device.
/// </summary>
/// <param name="UserId">The signed-in user.</param>
/// <param name="SessionId">The identifier of the session, the same for every token of it.</param>
/// <param name="StartedAtUtc">When the user signed in, in UTC.</param>
/// <param name="DeviceName">The name of the device, such as «Chrome · Windows», if known.</param>
/// <param name="Address">The IP address the session was last renewed from, if known.</param>
public sealed record RefreshTokenSession(
    Guid UserId, Guid SessionId, DateTime StartedAtUtc, string? DeviceName, string? Address);
