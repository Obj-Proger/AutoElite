namespace AutoElite.Application.Users.Authentication;

/// <summary>The failed sign-ins of an account, as the administrator sees them on the card of the user.</summary>
/// <param name="LockedUntilUtc">Until when sign-in is closed, in UTC, or <see langword="null"/> if it is open.</param>
/// <param name="FailedSignIns">The wrong passwords or codes in a row since the last good sign-in or lockout.</param>
/// <param name="LastFailedAtUtc">When the last wrong password or code was entered, in UTC, if ever.</param>
/// <param name="LastFailedAddress">The IP address the last wrong password or code came from, if known.</param>
public sealed record SignInLockout(DateTime? LockedUntilUtc, int FailedSignIns, DateTime? LastFailedAtUtc, string? LastFailedAddress);
