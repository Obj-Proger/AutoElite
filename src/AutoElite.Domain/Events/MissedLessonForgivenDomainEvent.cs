namespace AutoElite.Domain.Events;

/// <summary>Raised when the school takes back what followed a missed driving lesson; the student is told.</summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="BookingId">The identifier of the booking.</param>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="ReturnedHours">The hours returned, or <see langword="null"/> when a charged service was taken off.</param>
/// <param name="StartUtc">The UTC start of the lesson.</param>
/// <param name="OccurredOnUtc">The UTC time of the decision.</param>
public sealed record MissedLessonForgivenDomainEvent(
    Guid SlotId,
    Guid BookingId,
    Guid ContractId,
    Guid StudentId,
    decimal? ReturnedHours,
    DateTime StartUtc,
    DateTime OccurredOnUtc) : IDomainEvent;
