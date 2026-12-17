namespace AutoElite.Application.Users.GetUserHandover;

/// <summary>
/// Tells what a user leaves behind when deactivated: the students of active contracts the user curates and the open
/// leads the user is responsible for, so that the deactivation can name who takes them over.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.ManageUsers)]
public sealed record GetUserHandoverQuery(Guid UserId) : IQuery<UserHandover>;

/// <summary>What a user leaves behind.</summary>
/// <param name="Students">The active contracts the user curates.</param>
/// <param name="OpenLeads">The new and in-progress leads the user is responsible for.</param>
public sealed record UserHandover(int Students, int OpenLeads);
