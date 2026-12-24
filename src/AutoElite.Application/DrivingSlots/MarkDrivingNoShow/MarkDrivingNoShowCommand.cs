namespace AutoElite.Application.DrivingSlots.MarkDrivingNoShow;

/// <summary>
/// Records that the student did not come to a booked lesson of the signed-in instructor that has started. The
/// consequence the school chose for a missed lesson follows, such as burned hours.
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="Note">The note to the student, if any.</param>
/// <param name="ColleagueNote">A note for instructors and staff the student never sees, if any.</param>
[RequireRoles(UserRole.DrivingInstructor)]
public sealed record MarkDrivingNoShowCommand(Guid SlotId, string? Note = null, string? ColleagueNote = null) : ICommand;
