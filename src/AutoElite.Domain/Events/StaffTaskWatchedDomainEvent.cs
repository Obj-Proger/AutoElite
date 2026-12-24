namespace AutoElite.Domain.Events;

/// <summary>Raised when a staff member is asked to follow a task; they are told of it.</summary>
/// <param name="TaskId">The identifier of the task.</param>
/// <param name="WatcherId">The new watcher.</param>
/// <param name="AddedByUserId">Who added the watcher.</param>
/// <param name="OccurredOnUtc">The UTC time the watcher was added.</param>
public sealed record StaffTaskWatchedDomainEvent(
    Guid TaskId, Guid WatcherId, Guid AddedByUserId, DateTime OccurredOnUtc) : IDomainEvent;
