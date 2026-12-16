using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.CompleteSignIn;

/// <summary>
/// Completes signing in with a code: the six digits from the authenticator app, or one of the recovery codes for a lost
/// phone. Wrong codes count with wrong passwords towards closing sign-in.
/// </summary>
/// <param name="Challenge">The challenge <see cref="Login.LoginCommand"/> gave.</param>
/// <param name="Code">The code from the app or a recovery code.</param>
/// <param name="RememberDevice">Whether not to ask for the code on this device for the time the school sets.</param>
/// <param name="DeviceName">The name of the device for the list of sessions, as at the first step.</param>
[AllowAnonymousRequest]
public sealed record CompleteSignInCommand(string? Challenge, string? Code, bool RememberDevice = false, string? DeviceName = null)
    : ICommand<SignInOutcome>;
