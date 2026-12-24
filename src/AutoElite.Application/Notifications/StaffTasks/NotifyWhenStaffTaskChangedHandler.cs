using AutoElite.Application.Common.Events;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Users;

namespace AutoElite.Application.Notifications.StaffTasks;

/// <summary>
/// Tells the people of a task, which are its assignee, whoever set it and its watchers, about a comment, a check of the work
/// or the end of the task; whoever did it is not told.
/// </summary>
internal sealed class NotifyWhenStaffTaskChangedHandler(
    IRepository<StaffTask> taskRepository,
    IUserRepository userRepository,
    Notifier notifier) : IDomainEventHandler<StaffTaskChangedDomainEvent>
{
    /// <summary>The longest part of a comment shown in a notification.</summary>
    private const int MaxCommentLength = 300;

    /// <inheritdoc />
    public async Task Handle(StaffTaskChangedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        if (await taskRepository.GetByIdAsync(domainEvent.TaskId, cancellationToken) is not { } task)
            return;

        IEnumerable<Guid> people = [task.AssigneeId, .. task.WatcherIds];
        if (task.SetByUserId is { } authorId)
            people = people.Append(authorId);

        var actor = await userRepository.GetByIdAsync(domainEvent.ChangedByUserId, cancellationToken);
        await notifier.NotifyAllAsync(
            people.Where(userId => userId != domainEvent.ChangedByUserId),
            NotificationType.TaskChanged,
            EntityReference.Create(EntityKind.StaffTask, task.Id).Value,
            TextOf(domainEvent),
            domainEvent.OccurredOnUtc,
            cancellationToken,
            task.Title,
            actor?.FullName.ToString(),
            Shorten(domainEvent.Comment));
    }

    private static string TextOf(StaffTaskChangedDomainEvent domainEvent) => domainEvent.Change switch
    {
        StaffTaskChange.Commented => NotificationTexts.TaskCommented,
        StaffTaskChange.SentToReview => NotificationTexts.TaskSentToReview,
        StaffTaskChange.Returned when domainEvent.Comment is not null => NotificationTexts.TaskReturnedWithReason,
        StaffTaskChange.Returned => NotificationTexts.TaskReturned,
        _ => NotificationTexts.TaskCompleted
    };

    private static string? Shorten(string? comment) =>
        comment?.Length > MaxCommentLength ? string.Concat(comment.AsSpan(0, MaxCommentLength), "…") : comment;
}
