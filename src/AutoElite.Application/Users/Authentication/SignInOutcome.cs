namespace AutoElite.Application.Users.Authentication;

/// <summary>How a step of signing in ended, when the password or the code was accepted as far as it goes.</summary>
public enum SignInStatus
{
    /// <summary>The user is signed in: the outcome holds the tokens of the session.</summary>
    SignedIn = 1,

    /// <summary>
    /// The password is right, and the user signs in with a code: the outcome holds the challenge to present with the code
    /// from the authenticator app or a recovery code.
    /// </summary>
    CodeRequired = 2,

    /// <summary>Too many wrong passwords or codes in a row: sign-in is closed until the time the outcome gives.</summary>
    LockedOut = 3
}

/// <summary>
/// The outcome of a step of signing in. Wrong passwords and codes, unconfirmed addresses and deactivated users are
/// errors; the outcome tells the steps a client goes through.
/// </summary>
/// <param name="Status">How the step ended.</param>
/// <param name="Tokens">The tokens of the session, when the user is signed in.</param>
/// <param name="Challenge">The challenge to present with the code, when a code is required.</param>
/// <param name="LockedUntilUtc">Until when sign-in is closed, in UTC, when it is.</param>
/// <param name="TrustedDevice">
/// The token that spares this device the code at later sign-ins, when the user asked for it and the school allows it.
/// </param>
/// <param name="TrustedDeviceDays">
/// For how many days a device the user marks at the code step is spared the code, when a code is required; 0 when the
/// school does not let devices be remembered.
/// </param>
public sealed record SignInOutcome(
    SignInStatus Status,
    AuthTokens? Tokens = null,
    IssuedToken? Challenge = null,
    DateTime? LockedUntilUtc = null,
    IssuedToken? TrustedDevice = null,
    int? TrustedDeviceDays = null)
{
    /// <summary>The user is signed in.</summary>
    /// <param name="tokens">The tokens of the session.</param>
    /// <param name="trustedDevice">The token of the device, if it was marked.</param>
    public static SignInOutcome SignedIn(AuthTokens tokens, IssuedToken? trustedDevice = null) =>
        new(SignInStatus.SignedIn, Tokens: tokens, TrustedDevice: trustedDevice);

    /// <summary>The code is required.</summary>
    /// <param name="challenge">The challenge to present with the code.</param>
    /// <param name="trustedDeviceDays">For how many days a marked device is spared the code; 0 when it cannot be marked.</param>
    public static SignInOutcome CodeRequired(IssuedToken challenge, int trustedDeviceDays) =>
        new(SignInStatus.CodeRequired, Challenge: challenge, TrustedDeviceDays: trustedDeviceDays);

    /// <summary>Sign-in is closed.</summary>
    /// <param name="lockedUntilUtc">Until when, in UTC.</param>
    public static SignInOutcome LockedOut(DateTime lockedUntilUtc) => new(SignInStatus.LockedOut, LockedUntilUtc: lockedUntilUtc);
}
