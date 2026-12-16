using AutoElite.Client.Api.Models;

namespace AutoElite.Client.Authentication;

/// <summary>Where a sign-in stands after the password or the code was sent.</summary>
/// <param name="Status">
/// <see cref="SignInStatus.SignedIn"/> when the session has started, <see cref="SignInStatus.CodeRequired"/> when the code
/// from the authenticator app (or a recovery code) must follow, or <see cref="SignInStatus.LockedOut"/> when sign-in is
/// closed after too many wrong passwords or codes.
/// </param>
/// <param name="Challenge">The challenge to send with the code, when the code is required.</param>
/// <param name="LockedUntil">Until when sign-in is closed, when it is.</param>
/// <param name="TrustedDeviceDays">
/// For how many days a device the user marks at the code step is spared the code, when the code is required; 0 when the
/// school does not let devices be remembered.
/// </param>
public sealed record SignInStep(
    SignInStatus Status,
    string? Challenge = null,
    DateTimeOffset? LockedUntil = null,
    int TrustedDeviceDays = 0)
{
    /// <summary>Gets the step of a sign-in that has started the session.</summary>
    public static SignInStep SignedIn { get; } = new(SignInStatus.SignedIn);

    /// <summary>Reads the step from the answer of the API, for any status but <see cref="SignInStatus.SignedIn"/>.</summary>
    /// <param name="status">The status the API answered.</param>
    /// <param name="challenge">The challenge the API answered, if any.</param>
    /// <param name="lockedUntil">Until when sign-in is closed, if the API said so.</param>
    /// <param name="trustedDeviceDays">For how many days a marked device is spared the code, if the API said so.</param>
    /// <exception cref="InvalidOperationException">The answer is not a complete step.</exception>
    internal static SignInStep Of(SignInStatus? status, IssuedToken? challenge, DateTimeOffset? lockedUntil, int? trustedDeviceDays)
    {
        return status switch
        {
            SignInStatus.CodeRequired when challenge?.Value is { } value =>
                new SignInStep(SignInStatus.CodeRequired, Challenge: value, TrustedDeviceDays: trustedDeviceDays ?? 0),
            SignInStatus.LockedOut when lockedUntil is { } until => new SignInStep(SignInStatus.LockedOut, LockedUntil: until),
            _ => throw new InvalidOperationException($"The API answered the sign-in with an incomplete step {status}.")
        };
    }
}
