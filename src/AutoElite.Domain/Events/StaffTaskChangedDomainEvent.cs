using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Events;

/// <summary>Raised when someone moves a staff task on or comments on it; the other people of the task are told.</summary>
/// <param name="TaskId">The identifier of the task.</param>
/// <param name="Change">What happened.</param>
/// <param name="ChangedByUserId">Who did it.</param>
/// <param name="Comment">What they wrote: the comment, or why the task was returned, if they said.</param>
/// <param name="OccurredOnUtc">The UTC time of the change.</param>
public sealed record StaffTaskChangedDomainEvent(
    Guid TaskId, StaffTaskChange Change, Guid ChangedByUserId, string? Comment, DateTime OccurredOnUtc) : IDomainEvent;
