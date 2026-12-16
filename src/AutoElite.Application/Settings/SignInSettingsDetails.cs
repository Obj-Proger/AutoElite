namespace AutoElite.Application.Settings;

/// <summary>
/// The section «Sign-in security» of the settings, which only administrators read: who must sign in with a code from an
/// authenticator app, how a guessed password is stopped, how long sessions live and how long the access log keeps
/// its entries. Durations are in whole minutes, except where the name says days or years.
/// </summary>
/// <param name="TwoFactorRoles">The roles besides the administrator whose holders must sign in with a code.</param>
/// <param name="TwoFactorGraceSignIns">The sign-ins without a code left to a user once a code becomes required.</param>
/// <param name="TrustedDeviceDays">How many days a device of the user is spared the code; 0 asks at every sign-in.</param>
/// <param name="MaxFailedSignIns">The wrong passwords or codes in a row that close sign-in.</param>
/// <param name="LockoutMinutes">How long sign-in stays closed.</param>
/// <param name="SessionIdleDays">How many days an unused session lives.</param>
/// <param name="AccessLogRetentionYears">How many years the log of access to personal data keeps an entry.</param>
public sealed record SignInSettingsDetails(
    IReadOnlyList<UserRole> TwoFactorRoles,
    int TwoFactorGraceSignIns,
    int TrustedDeviceDays,
    int MaxFailedSignIns,
    int LockoutMinutes,
    int SessionIdleDays,
    int AccessLogRetentionYears)
{
    /// <summary>Copies the sign-in rules of the settings record.</summary>
    /// <param name="settings">The settings record.</param>
    public static SignInSettingsDetails From(SchoolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new SignInSettingsDetails(
            settings.TwoFactorRoles,
            settings.TwoFactorGraceSignIns,
            (int)settings.TrustedDeviceLifetime.TotalDays,
            settings.MaxFailedSignIns,
            (int)settings.LockoutDuration.TotalMinutes,
            (int)settings.SessionIdleLifetime.TotalDays,
            settings.AccessLogRetentionYears);
    }
}
