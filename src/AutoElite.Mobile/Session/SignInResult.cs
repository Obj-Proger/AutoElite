namespace AutoElite.Mobile.Session;

/// <summary>Where a sign-in stands after the password or the code was sent, and what the user is asked next.</summary>
/// <param name="Outcome">How the step ended.</param>
/// <param name="Challenge">The challenge to send with the code, when the code is required.</param>
/// <param name="LockedUntil">Until when sign-in is closed, when it is.</param>
/// <param name="TrustedDeviceDays">
/// For how many days the device may be spared the code, when the code is required; 0 when the school does not allow it.
/// </param>
/// <param name="MustSetUpTwoFactor">
/// Whether the signed-in user must set up the sign-in code before anything else, as the school requires it for their role.
/// </param>
/// <param name="HasAgreementToAccept">Whether the signed-in user has an edition of the signature agreement to accept.</param>
public sealed record SignInResult(
    SignInOutcome Outcome,
    string? Challenge = null,
    DateTimeOffset? LockedUntil = null,
    int TrustedDeviceDays = 0,
    bool MustSetUpTwoFactor = false,
    bool HasAgreementToAccept = false)
{
    /// <summary>Creates the result of a step that ended without a session or a next step.</summary>
    /// <param name="outcome">How the step ended.</param>
    /// <returns>The result.</returns>
    public static SignInResult Of(SignInOutcome outcome) => new(outcome);
}
