namespace AutoElite.Application.Users.EndMyOtherSessions;

/// <summary>
/// Ends every session of the signed-in user except the one of this device, for example when the password may have
/// been seen by someone.
/// </summary>
public sealed record EndMyOtherSessionsCommand : ICommand;
