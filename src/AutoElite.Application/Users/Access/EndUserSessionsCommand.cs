namespace AutoElite.Application.Users.Access;

/// <summary>
/// Ends every session of a user, as after a stolen phone: no device can renew its session, and each signs in again once
/// its access token expires, within minutes.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record EndUserSessionsCommand(Guid UserId) : ICommand;
