namespace AutoElite.Application.Users.Authentication;

/// <summary>What an access token grants besides the user's identity, branch and roles.</summary>
/// <param name="SessionId">The session the token belongs to, so that the user can tell this device in the list of sessions.</param>
/// <param name="MustSetUpTwoFactor">
/// Whether the school requires a code of the user, who has used up the sign-ins without one: the token then allows only
/// connecting an authenticator app, until the session is renewed after it.
/// </param>
public sealed record AccessGrant(Guid SessionId, bool MustSetUpTwoFactor = false);
