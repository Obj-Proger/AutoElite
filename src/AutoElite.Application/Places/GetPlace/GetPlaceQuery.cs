namespace AutoElite.Application.Places.GetPlace;

/// <summary>Reads one place. A driving instructor sees the places of their branch and the shared ones.</summary>
/// <param name="PlaceId">The identifier of the place.</param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record GetPlaceQuery(Guid PlaceId) : IQuery<PlaceItem>;
