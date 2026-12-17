namespace AutoElite.Application.Users.DeactivateUser;

/// <summary>
/// Deactivates a user (FR-1.6): the data stays for history, but the user can no longer sign in, and every session
/// ends at once. Managers deactivate only students of their branch; nobody deactivates their own account, and the
/// school keeps at least one active administrator. The students a manager curates go to the manager named, who must
/// be named when there are any; the manager's open leads go to the manager named, or back to the pool of the branch.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="StudentsCuratorId">The manager who takes over the students of active contracts the user curates.</param>
/// <param name="LeadsManagerId">The manager who takes over the user's open leads; empty to return them to the pool.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.ManageUsers)]
public sealed record DeactivateUserCommand(Guid UserId, Guid? StudentsCuratorId = null, Guid? LeadsManagerId = null)
    : ICommand;
