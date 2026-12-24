using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;

namespace AutoElite.Application.Notifications.StaffTasks;

/// <summary>Tells a staff member that they were asked to follow a task, unless they added themselves or do the task.</summary>
internal sealed class NotifyWhenStaffTaskWatchedHandler(
    IRepository<StaffTask> taskRepository,
    StaffTaskNotices taskNotices,
    Notifier notifier) : IDomainEventHandler<StaffTaskWatchedDomainEvent>
{
    /// <inheritdoc />
    public async Task Handle(StaffTaskWatchedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var watcherId = domainEvent.WatcherId;
        if (watcherId == domainEvent.AddedByUserId
            || await taskRepository.GetByIdAsync(domainEvent.TaskId, cancellationToken) is not { } task
            || task.AssigneeId == watcherId
            || !task.WatcherIds.Contains(watcherId))
            return;

        await notifier.NotifyAsync(
            watcherId,
            NotificationType.TaskChanged,
            EntityReference.Create(EntityKind.StaffTask, task.Id).Value,
            NotificationTexts.TaskWatched,
            domainEvent.OccurredOnUtc,
            cancellationToken,
            task.Title,
            await taskNotices.LocalDeadlineAsync(task, cancellationToken));
    }
}
