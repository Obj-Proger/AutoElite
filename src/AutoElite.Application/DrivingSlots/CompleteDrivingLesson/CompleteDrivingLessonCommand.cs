namespace AutoElite.Application.DrivingSlots.CompleteDrivingLesson;

/// <summary>
/// Completes a booked lesson of the signed-in instructor that has started: records the actual hours, the skill
/// grades and the notes (FR-6.6). The hours are added to the practice of the contract and the grades update its quality
/// score (FR-6.7).
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="ActualHours">How long the lesson actually lasted, in hours, with at most two decimals.</param>
/// <param name="Grades">The grades, at most one per skill; empty for an ungraded lesson.</param>
/// <param name="Note">The note to the student, if any.</param>
/// <param name="ColleagueNote">A note for instructors and staff the student never sees, if any.</param>
/// <param name="OdometerKm">The mileage of the vehicle after the lesson, if recorded.</param>
/// <param name="OpenSkillIds">The skills whose grades the student sees from now on; empty to leave the access as it is.</param>
[RequireRoles(UserRole.DrivingInstructor)]
public sealed record CompleteDrivingLessonCommand(
    Guid SlotId,
    decimal ActualHours,
    IReadOnlyList<SkillGradeInput>? Grades = null,
    string? Note = null,
    string? ColleagueNote = null,
    int? OdometerKm = null,
    IReadOnlyList<Guid>? OpenSkillIds = null) : ICommand;
