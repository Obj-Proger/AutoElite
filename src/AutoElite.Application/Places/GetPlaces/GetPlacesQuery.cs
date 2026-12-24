namespace AutoElite.Application.Places.GetPlaces;

/// <summary>
/// Reads the places sorted by name, for example to choose one for driving slots. A driving instructor sees
/// the places of their branch and the shared ones.
/// </summary>
/// <param name="BranchId">Only places of this branch.</param>
/// <param name="IsActive">Only places in use or only those no longer used.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor)]
public sealed record GetPlacesQuery(Guid? BranchId = null, bool? IsActive = null) : IQuery<IReadOnlyList<PlaceItem>>;
