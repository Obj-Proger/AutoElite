namespace AutoElite.Application.Places.UpdatePlace;

/// <summary>Changes the details of a place in use.</summary>
/// <param name="PlaceId">The identifier of the place.</param>
/// <param name="Name">The name.</param>
/// <param name="Kind">A training ground or a meeting point.</param>
/// <param name="City">The city.</param>
/// <param name="Street">The street, building and other details.</param>
/// <param name="MapLink">A web link to the place on a map; empty for none.</param>
/// <param name="Description">Directions and what is available; empty removes it.</param>
/// <param name="BranchId">The branch the place belongs to; empty for a place shared by all branches.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdatePlaceCommand(
    Guid PlaceId,
    string? Name,
    PlaceKind Kind,
    string? City,
    string? Street,
    string? MapLink = null,
    string? Description = null,
    Guid? BranchId = null) : ICommand;
