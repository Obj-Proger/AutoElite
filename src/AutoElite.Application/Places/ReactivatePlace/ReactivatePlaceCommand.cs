namespace AutoElite.Application.Places.ReactivatePlace;

/// <summary>Starts using a place again.</summary>
/// <param name="PlaceId">The identifier of the place.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ReactivatePlaceCommand(Guid PlaceId) : ICommand;
