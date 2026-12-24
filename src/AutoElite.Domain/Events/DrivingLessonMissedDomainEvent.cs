namespace AutoElite.Domain.Events;

/// <summary>Raised when a student cancels a driving lesson late or does not come to it.</summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="BookingId">The identifier of the booking.</param>
/// <param name="ContractId">The identifier of the contract.</param>
/// <param name="StudentId">The identifier of the student.</param>
/// <param name="IsNoShow">Whether the student did not come; otherwise they cancelled late.</param>
/// <param name="BurnedHours">The hours written off, if any.</param>
/// <param name="ChargedService">The name of the service added to the contract, if any.</param>
/// <param name="StartUtc">The UTC start of the lesson.</param>
/// <param name="OccurredOnUtc">The UTC time it was recorded.</param>
public sealed record DrivingLessonMissedDomainEvent(
    Guid SlotId,
    Guid BookingId,
    Guid ContractId,
    Guid StudentId,
    bool IsNoShow,
    decimal? BurnedHours,
    string? ChargedService,
    DateTime StartUtc,
    DateTime OccurredOnUtc) : IDomainEvent;
