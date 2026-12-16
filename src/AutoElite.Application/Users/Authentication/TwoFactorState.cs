namespace AutoElite.Application.Users.Authentication;

/// <summary>Whether a user signs in with a code from an authenticator app, and what is left of the ways around it.</summary>
/// <param name="Enabled">Whether sign-in asks for a code after the password.</param>
/// <param name="EnabledAtUtc">When the user connected the app, in UTC, if the code is asked.</param>
/// <param name="RecoveryCodesLeft">How many single-use recovery codes are left, for a lost phone.</param>
/// <param name="GraceSignInsUsed">
/// How many times the user signed in without a code while the code was required of them; reset when the user connects
/// the app.
/// </param>
public sealed record TwoFactorState(bool Enabled, DateTime? EnabledAtUtc, int RecoveryCodesLeft, int GraceSignInsUsed);
