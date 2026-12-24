namespace AutoElite.Application.Places.CreatePlace;

/// <summary>Adds a place: a closed area or a starting point in the city (FR-6.2).</summary>
/// <param name="Name">The name.</param>
/// <param name="Kind">A training ground or a meeting point.</param>
/// <param name="City">The city.</param>
/// <param name="Street">The street, building and other details.</param>
/// <param name="MapLink">A web link to the place on a map; empty for none.</param>
/// <param name="Description">Directions and what is available, if any.</param>
/// <param name="BranchId">The branch the place belongs to; empty for a place shared by all branches.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record CreatePlaceCommand(
    string? Name,
    PlaceKind Kind,
    string? City,
    string? Street,
    string? MapLink = null,
    string? Description = null,
    Guid? BranchId = null) : ICommand<Guid>;
