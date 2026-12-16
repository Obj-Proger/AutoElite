namespace AutoElite.Application.Settings.UpdateSignInSettings;

/// <summary>
/// Replaces the section «Sign-in security» of the settings. The changes hold from the next sign-in: sessions already
/// started keep their lifetime, and an account already locked stays locked until its own time. The ranges are checked
/// by the domain.
/// </summary>
/// <param name="TwoFactorRoles">
/// The roles besides the administrator whose holders must sign in with a code from an authenticator app; the
/// administrator always must.
/// </param>
/// <param name="TwoFactorGraceSignIns">The sign-ins without a code left once one is required, from 0 to 10.</param>
/// <param name="TrustedDeviceDays">How many days a device of the user is spared the code, from 0 to 90.</param>
/// <param name="MaxFailedSignIns">The wrong passwords or codes in a row that close sign-in, from 3 to 20.</param>
/// <param name="LockoutMinutes">How long sign-in stays closed, from 1 minute to 24 hours.</param>
/// <param name="SessionIdleDays">How many days an unused session lives, from 1 to 90.</param>
/// <param name="AccessLogRetentionYears">How many years the access log keeps an entry, from 1 to 10.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateSignInSettingsCommand(
    IReadOnlyList<UserRole>? TwoFactorRoles,
    int TwoFactorGraceSignIns,
    int TrustedDeviceDays,
    int MaxFailedSignIns,
    int LockoutMinutes,
    int SessionIdleDays,
    int AccessLogRetentionYears) : ICommand;
