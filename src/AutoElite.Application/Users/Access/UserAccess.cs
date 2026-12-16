using AutoElite.Application.SignatureAgreements;

namespace AutoElite.Application.Users.Access;

/// <summary>How a user signs in, for the administrator: closed sign-in, the code, the sessions.</summary>
/// <param name="LockedUntilUtc">Until when sign-in is closed after wrong passwords or codes, in UTC; null when open.</param>
/// <param name="FailedSignIns">How many wrong passwords and codes in a row are counted now.</param>
/// <param name="LastFailedSignInAtUtc">When the last wrong password or code was entered, in UTC.</param>
/// <param name="LastFailedSignInAddress">The IP address the last wrong password or code came from.</param>
/// <param name="TwoFactorEnabled">Whether sign-in asks the user for a code from an authenticator app.</param>
/// <param name="TwoFactorEnabledAtUtc">When the user connected the app, in UTC.</param>
/// <param name="TwoFactorRequired">Whether the school requires the code of one of the user's roles.</param>
/// <param name="TwoFactorSetUpAtNextSignIn">
/// Whether the user must connect the app at the next sign-in: the code is required, and no sign-ins without it are left.
/// </param>
/// <param name="ActiveSessions">On how many devices the user is signed in.</param>
/// <param name="LastActiveAtUtc">When a session of the user was last started or renewed, in UTC.</param>
/// <param name="SignatureAgreement">The edition of the agreement on the electronic signature the user accepted last, if any.</param>
public sealed record UserAccess(
    DateTime? LockedUntilUtc,
    int FailedSignIns,
    DateTime? LastFailedSignInAtUtc,
    string? LastFailedSignInAddress,
    bool TwoFactorEnabled,
    DateTime? TwoFactorEnabledAtUtc,
    bool TwoFactorRequired,
    bool TwoFactorSetUpAtNextSignIn,
    int ActiveSessions,
    DateTime? LastActiveAtUtc,
    SignatureAgreementStatus? SignatureAgreement);
