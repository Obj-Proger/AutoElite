namespace AutoElite.Domain.Events;

/// <summary>Raised when a student gets, changes or loses their own driving instructor.</summary>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="PreviousInstructorId">The instructor before, if any.</param>
/// <param name="InstructorId">The instructor now, if any.</param>
/// <param name="ChangedByUserId">Who made the change: the student, an instructor or a manager.</param>
/// <param name="Reason">Why, if given.</param>
/// <param name="OccurredOnUtc">The UTC time of the change.</param>
public sealed record OwnInstructorChangedDomainEvent(
    Guid ContractId,
    Guid StudentId,
    Guid? PreviousInstructorId,
    Guid? InstructorId,
    Guid ChangedByUserId,
    string? Reason,
    DateTime OccurredOnUtc) : IDomainEvent;
