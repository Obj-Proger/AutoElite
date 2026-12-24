namespace AutoElite.Application.Places.DeactivatePlace;

/// <summary>Stops using a place; past lessons keep referring to it.</summary>
/// <param name="PlaceId">The identifier of the place.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeactivatePlaceCommand(Guid PlaceId) : ICommand;
