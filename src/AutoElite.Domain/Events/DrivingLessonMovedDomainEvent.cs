namespace AutoElite.Domain.Events;

/// <summary>
/// Raised when a booked driving lesson is moved to another time, instructor or place; the student and the instructors
/// are told.
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="PreviousInstructorId">The instructor before the move.</param>
/// <param name="InstructorId">The instructor after the move.</param>
/// <param name="PreviousStartUtc">The UTC start before the move.</param>
/// <param name="StartUtc">The UTC start after the move.</param>
/// <param name="MovedByUserId">The staff member who moved the lesson.</param>
/// <param name="OccurredOnUtc">The UTC time of the move.</param>
public sealed record DrivingLessonMovedDomainEvent(
    Guid SlotId,
    Guid StudentId,
    Guid PreviousInstructorId,
    Guid InstructorId,
    DateTime PreviousStartUtc,
    DateTime StartUtc,
    Guid MovedByUserId,
    DateTime OccurredOnUtc) : IDomainEvent;
