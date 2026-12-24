namespace AutoElite.Domain.Events;

/// <summary>Raised when a free driving window is offered to a student from the waiting list.</summary>
/// <param name="EntryId">The identifier of the student's place in the list.</param>
/// <param name="SlotId">The identifier of the window.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="InstructorId">The instructor of the window.</param>
/// <param name="StartUtc">The UTC start of the window.</param>
/// <param name="HeldUntilUtc">Until when the window is held for the student, or <see langword="null"/> when everyone waiting sees it.</param>
/// <param name="OccurredOnUtc">The UTC time of the offer.</param>
public sealed record DrivingWindowOfferedDomainEvent(
    Guid EntryId,
    Guid SlotId,
    Guid StudentId,
    Guid ContractId,
    Guid InstructorId,
    DateTime StartUtc,
    DateTime? HeldUntilUtc,
    DateTime OccurredOnUtc) : IDomainEvent;
