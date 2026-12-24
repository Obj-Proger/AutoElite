using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Events;

/// <summary>Raised when an instructor is chosen to conduct an exam; they are notified unless they chose themselves.</summary>
/// <param name="ExamId">The identifier of the exam.</param>
/// <param name="GroupId">The identifier of the study group.</param>
/// <param name="ExaminerId">The instructor who conducts the exam.</param>
/// <param name="Kind">Theory or practice.</param>
/// <param name="ScheduledAtUtc">When the exam starts.</param>
/// <param name="AssignedByUserId">Who chose the instructor.</param>
/// <param name="OccurredOnUtc">The UTC time the instructor was chosen.</param>
public sealed record ExaminerAssignedDomainEvent(
    Guid ExamId,
    Guid GroupId,
    Guid ExaminerId,
    ExamKind Kind,
    DateTime ScheduledAtUtc,
    Guid AssignedByUserId,
    DateTime OccurredOnUtc) : IDomainEvent;
