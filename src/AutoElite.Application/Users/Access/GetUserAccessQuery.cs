namespace AutoElite.Application.Users.Access;

/// <summary>Reads how a user signs in, for the «Access» block of the user card.</summary>
/// <param name="UserId">The identifier of the user.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record GetUserAccessQuery(Guid UserId) : IQuery<UserAccess>;
