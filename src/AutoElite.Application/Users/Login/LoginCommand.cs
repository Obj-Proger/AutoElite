using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.Login;

/// <summary>
/// Signs a user in with email and password (FR-1.2): starts a session, or, for a user who signs in with a code, gives the
/// challenge to complete with <see cref="CompleteSignIn.CompleteSignInCommand"/>.
/// </summary>
/// <param name="Email">The email address the user was invited with.</param>
/// <param name="Password">The password.</param>
/// <param name="DeviceName">
/// The name of the device for the list of sessions, such as the model of the phone; a browser leaves it out and is
/// named after its User-Agent.
/// </param>
/// <param name="TrustedDevice">
/// The token the device got when the user asked not to be asked for the code on it; while it is valid, the code is not
/// asked.
/// </param>
[AllowAnonymousRequest]
public sealed record LoginCommand(string? Email, string? Password, string? DeviceName = null, string? TrustedDevice = null)
    : ICommand<SignInOutcome>;
