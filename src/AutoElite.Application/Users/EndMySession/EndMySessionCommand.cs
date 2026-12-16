namespace AutoElite.Application.Users.EndMySession;

/// <summary>
/// Ends one session of the signed-in user, for example on a lost phone: the device can no longer renew it and has to
/// sign in again once its access token expires, within minutes.
/// </summary>
/// <param name="SessionId">The identifier of the session, from the list of sessions.</param>
public sealed record EndMySessionCommand(Guid SessionId) : ICommand;
