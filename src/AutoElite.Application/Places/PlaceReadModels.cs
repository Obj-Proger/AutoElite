namespace AutoElite.Application.Places;

/// <summary>A place where practical lessons start: a training ground or a meeting point in the city.</summary>
/// <param name="Id">The identifier of the place.</param>
/// <param name="Name">The name.</param>
/// <param name="Kind">What the place is.</param>
/// <param name="City">The city of the address.</param>
/// <param name="Street">The street, building and other details of the address.</param>
/// <param name="MapLink">A link to the place on a map, if any.</param>
/// <param name="Description">Directions and what is available, if recorded.</param>
/// <param name="BranchId">The branch, or <see langword="null"/> if the place is shared.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="IsActive">Whether the place is in use.</param>
/// <param name="LessonsInMonth">The lessons held or booked here in the last 30 days.</param>
public sealed record PlaceItem(
    Guid Id,
    string Name,
    PlaceKind Kind,
    string City,
    string Street,
    string? MapLink,
    string? Description,
    Guid? BranchId,
    string? BranchName,
    bool IsActive,
    int LessonsInMonth);
