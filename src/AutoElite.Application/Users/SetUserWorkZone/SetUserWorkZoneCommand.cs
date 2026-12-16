namespace AutoElite.Application.Users.SetUserWorkZone;

/// <summary>
/// Sets the work zone of a user (administrators only): their own branch and either every branch or the other branches
/// whose leads, students, payments, schedule and chats a manager works with. Takes effect with the user's next access
/// token.
/// </summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="BranchId">
/// The user's own branch, which their new records are tied to; required unless the user works in every branch.
/// </param>
/// <param name="WorksInAllBranches">Whether the user works in every branch.</param>
/// <param name="OtherBranchIds">The other branches of the zone; ignored when the user works in every branch.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetUserWorkZoneCommand(
    Guid UserId, Guid? BranchId, bool WorksInAllBranches, IReadOnlyList<Guid> OtherBranchIds) : ICommand;
