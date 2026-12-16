namespace AutoElite.Application.Users.Access;

/// <summary>
/// Resets the code of a user who lost the phone and the recovery codes: sign-in stops asking for the code, the devices
/// the user marked are forgotten, and the user connects the app again at the next sign-in.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ResetUserTwoFactorCommand(Guid UserId) : ICommand;
