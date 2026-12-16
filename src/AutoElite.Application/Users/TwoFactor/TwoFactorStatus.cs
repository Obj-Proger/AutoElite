namespace AutoElite.Application.Users.TwoFactor;

/// <summary>How the signed-in user signs in with a code, and what the school requires of them.</summary>
/// <param name="Enabled">Whether sign-in asks for a code from an authenticator app after the password.</param>
/// <param name="EnabledAtUtc">When the app was connected, in UTC, if it is.</param>
/// <param name="RecoveryCodesLeft">How many unused recovery codes are left.</param>
/// <param name="Required">Whether the school requires a code of one of the user's roles, so it cannot be turned off.</param>
/// <param name="GraceSignInsLeft">
/// How many more times the user may sign in without a code while it is required and not connected; zero otherwise.
/// </param>
/// <param name="MustSetUp">Whether the user cannot do anything else until the app is connected.</param>
/// <param name="TrustedDeviceDays">For how many days a device the user marks is not asked for the code; zero if never.</param>
public sealed record TwoFactorStatus(
    bool Enabled,
    DateTime? EnabledAtUtc,
    int RecoveryCodesLeft,
    bool Required,
    int GraceSignInsLeft,
    bool MustSetUp,
    int TrustedDeviceDays);
