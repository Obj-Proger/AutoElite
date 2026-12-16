namespace AutoElite.Application.Users.Access;

/// <summary>Opens sign-in to a user before the time it closed for, and forgets the wrong passwords and codes.</summary>
/// <param name="UserId">The identifier of the user.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UnlockUserSignInCommand(Guid UserId) : ICommand;
