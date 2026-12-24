using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A task for a staff member with a deadline (FR-12.1..FR-12.4), optionally linked to another object such as a lead,
/// and optionally repeating.
/// </summary>
/// <remarks>
/// <para>
/// Completing a repeating task returns its next occurrence, due one period after the previous deadline (and after the
/// current time); the caller saves both. Reopening a task does not remove the occurrence already created.
/// </para>
/// <para>
/// A background job calls <see cref="MarkOverdue"/> for open tasks past their deadline; it raises
/// <see cref="StaffTaskOverdueDomainEvent"/> once, and moving the deadline allows a new reminder.
/// </para>
/// <para>
/// The system sets tasks of its own for deadlines such as the end of a document (<see cref="CreateForSource"/>), and closes
/// them when the reason is gone. Nobody is told of the change of such a task by it: the reminder of the deadline does that.
/// </para>
/// </remarks>
public sealed class StaffTask : AuditableEntity
{
    /// <summary>The longest title.</summary>
    public const int MaxTitleLength = 200;

    /// <summary>The longest description.</summary>
    public const int MaxDescriptionLength = 4000;

    /// <summary>The most staff members who can follow a task.</summary>
    public const int MaxWatchers = 20;

    private readonly List<Guid> _watcherIds = [];
    private readonly List<StaffTaskComment> _comments = [];

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; } = null!;

    /// <summary>Gets the description, if any.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the identifier of the staff member responsible for the task.</summary>
    public Guid AssigneeId { get; private set; }

    /// <summary>Gets the UTC deadline.</summary>
    public DateTime DueAtUtc { get; private set; }

    /// <summary>Gets the object the task is about, if any.</summary>
    public EntityReference? Subject { get; private set; }

    /// <summary>Gets how often the task repeats.</summary>
    public TaskRecurrence Recurrence { get; private set; }

    /// <summary>Gets the status.</summary>
    public StaffTaskStatus Status { get; private set; }

    /// <summary>Gets the UTC time the task was last completed, or <see langword="null"/> if it is open.</summary>
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the assignee was reminded that the task is overdue, if they were for the current deadline.</summary>
    public DateTime? OverdueNotifiedAtUtc { get; private set; }

    /// <summary>Gets how much the task matters.</summary>
    public TaskPriority Priority { get; private set; }

    /// <summary>Gets whether whoever set the task checks the work before the task is closed.</summary>
    public bool NeedsReview { get; private set; }

    /// <summary>Gets who set the task, or <see langword="null"/> for the system.</summary>
    public Guid? SetByUserId { get; private set; }

    /// <summary>
    /// Gets the record whose deadline made the system set the task, such as a document that ends, or <see langword="null"/>
    /// for a task set by a person.
    /// </summary>
    public Guid? SourceId { get; private set; }

    /// <summary>Gets the staff members who follow the task.</summary>
    public IReadOnlyList<Guid> WatcherIds => _watcherIds.AsReadOnly();

    /// <summary>Gets the comments.</summary>
    public IReadOnlyCollection<StaffTaskComment> Comments => _comments.AsReadOnly();

    private StaffTask(Guid id, Guid assigneeId, Guid? setByUserId, Guid? sourceId) : base(id)
    {
        AssigneeId = assigneeId;
        SetByUserId = setByUserId;
        SourceId = sourceId;
        Status = StaffTaskStatus.New;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StaffTask()
    {
    }

    /// <summary>
    /// Creates a task and raises <see cref="StaffTaskAssignedDomainEvent"/> so the assignee is notified, and
    /// <see cref="StaffTaskWatchedDomainEvent"/> for the watchers.
    /// </summary>
    /// <param name="content">What the task says; its deadline must be in the future.</param>
    /// <param name="assigneeId">The staff member responsible; checking the role is up to the caller.</param>
    /// <param name="setByUserId">The user setting the task, or <see langword="null"/> for the system.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The task, or the first validation failure encountered.</returns>
    public static Result<StaffTask> Create(StaffTaskContent content, Guid assigneeId, Guid? setByUserId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(content);

        var actorResult = ValidateActor(setByUserId);
        if (actorResult.IsFailure)
            return Result.Failure<StaffTask>(actorResult.Error);

        var taskResult = Build(content, assigneeId, setByUserId, null, utcNow);
        if (taskResult.IsFailure)
            return taskResult;

        var task = taskResult.Value;
        task.RaiseDomainEvent(new StaffTaskAssignedDomainEvent(task.Id, assigneeId, setByUserId, task.DueAtUtc, utcNow));
        task.TellWatchers(task._watcherIds, setByUserId, utcNow);

        return task;
    }

    /// <summary>Creates a task the system sets because of a deadline of another record; nobody is notified of it.</summary>
    /// <param name="content">What the task says; its deadline must be in the future.</param>
    /// <param name="assigneeId">The staff member responsible.</param>
    /// <param name="sourceId">The record the deadline belongs to, such as a document.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The task, or the first validation failure encountered.</returns>
    public static Result<StaffTask> CreateForSource(StaffTaskContent content, Guid assigneeId, Guid sourceId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(content);

        var sourceResult = Guard.NotEmpty(sourceId, DomainErrors.StaffTask.SourceIdEmpty);

        return sourceResult.IsSuccess
            ? Build(content, assigneeId, null, sourceId, utcNow)
            : Result.Failure<StaffTask>(sourceResult.Error);
    }

    /// <summary>Changes what an open task says, and tells the watchers it adds.</summary>
    /// <param name="content">What the task says now; a changed deadline must be in the future.</param>
    /// <param name="changedByUserId">The user changing the task, or <see langword="null"/> for the system.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the task is done, or the first validation failure encountered.</returns>
    public Result UpdateDetails(StaffTaskContent content, Guid? changedByUserId, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (Status == StaffTaskStatus.Done)
            return Result.Failure(DomainErrors.StaffTask.AlreadyDone);

        var actorResult = ValidateActor(changedByUserId);
        if (actorResult.IsFailure)
            return actorResult;

        List<Guid> before = [.. _watcherIds];
        var result = Apply(content, utcNow);
        if (result.IsSuccess)
            TellWatchers([.. _watcherIds.Except(before)], changedByUserId, utcNow);

        return result;
    }

    /// <summary>
    /// Gives an open task to another staff member and raises <see cref="StaffTaskAssignedDomainEvent"/>. A task on review
    /// starts anew: the work of the previous assignee was not accepted.
    /// </summary>
    /// <param name="assigneeId">The new assignee; checking the role is up to the caller.</param>
    /// <param name="reassignedByUserId">The user giving the task, or <see langword="null"/> for the system.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the task is done, an identifier is empty, or it is the current assignee.</returns>
    public Result Reassign(Guid assigneeId, Guid? reassignedByUserId, DateTime utcNow)
    {
        if (Status == StaffTaskStatus.Done)
            return Result.Failure(DomainErrors.StaffTask.AlreadyDone);

        var assigneeResult = Guard.NotEmpty(assigneeId, DomainErrors.StaffTask.AssigneeIdEmpty);
        if (assigneeResult.IsFailure)
            return Result.Failure(assigneeResult.Error);

        var actorResult = ValidateActor(reassignedByUserId);
        if (actorResult.IsFailure)
            return actorResult;

        if (assigneeId == AssigneeId)
            return Result.Failure(DomainErrors.StaffTask.AlreadyAssigned);

        AssigneeId = assigneeId;
        if (Status == StaffTaskStatus.OnReview)
            Status = StaffTaskStatus.New;

        RaiseDomainEvent(new StaffTaskAssignedDomainEvent(Id, assigneeId, reassignedByUserId, DueAtUtc, utcNow));

        return Result.Success();
    }

    /// <summary>Starts work on a new task.</summary>
    /// <returns>A failure if the task is not new.</returns>
    public Result Start()
    {
        if (Status != StaffTaskStatus.New)
            return Result.Failure(DomainErrors.StaffTask.NotNew);

        Status = StaffTaskStatus.InProgress;

        return Result.Success();
    }

    /// <summary>
    /// Asks whoever set the task to check the finished work, and raises <see cref="StaffTaskChangedDomainEvent"/>.
    /// </summary>
    /// <param name="sentByUserId">The user who finished the work.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the task is done, already on review, or closed without a check.</returns>
    public Result SendToReview(Guid sentByUserId, DateTime utcNow)
    {
        if (Status == StaffTaskStatus.Done)
            return Result.Failure(DomainErrors.StaffTask.AlreadyDone);

        if (Status == StaffTaskStatus.OnReview)
            return Result.Failure(DomainErrors.StaffTask.AlreadyOnReview);

        if (!NeedsReview)
            return Result.Failure(DomainErrors.StaffTask.ReviewNotNeeded);

        var actorResult = ValidateActor(sentByUserId);
        if (actorResult.IsFailure)
            return actorResult;

        Status = StaffTaskStatus.OnReview;
        RaiseDomainEvent(new StaffTaskChangedDomainEvent(Id, StaffTaskChange.SentToReview, sentByUserId, null, utcNow));

        return Result.Success();
    }

    /// <summary>
    /// Returns a task on review to its assignee and raises <see cref="StaffTaskChangedDomainEvent"/>. The reason stays as a
    /// comment.
    /// </summary>
    /// <param name="returnedByUserId">The user who checked the work.</param>
    /// <param name="reason">What to redo, if they say.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>A failure if the task is not on review or the reason is too long.</returns>
    public Result ReturnToWork(Guid returnedByUserId, string? reason, DateTime utcNow)
    {
        if (Status != StaffTaskStatus.OnReview)
            return Result.Failure(DomainErrors.StaffTask.NotOnReview);

        var actorResult = ValidateActor(returnedByUserId);
        if (actorResult.IsFailure)
            return actorResult;

        StaffTaskComment? comment = null;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            var commentResult = StaffTaskComment.Create(returnedByUserId, reason, utcNow);
            if (commentResult.IsFailure)
                return Result.Failure(commentResult.Error);

            comment = commentResult.Value;
            _comments.Add(comment);
        }

        Status = StaffTaskStatus.InProgress;
        RaiseDomainEvent(new StaffTaskChangedDomainEvent(Id, StaffTaskChange.Returned, returnedByUserId, comment?.Text, utcNow));

        return Result.Success();
    }

    /// <summary>Adds a comment and raises <see cref="StaffTaskChangedDomainEvent"/>; a done task can be commented on too.</summary>
    /// <param name="authorId">Who writes.</param>
    /// <param name="text">The text. Required.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The comment, or the first validation failure encountered.</returns>
    public Result<StaffTaskComment> AddComment(Guid authorId, string? text, DateTime utcNow)
    {
        var commentResult = StaffTaskComment.Create(authorId, text, utcNow);
        if (commentResult.IsFailure)
            return commentResult;

        var comment = commentResult.Value;
        _comments.Add(comment);
        RaiseDomainEvent(new StaffTaskChangedDomainEvent(Id, StaffTaskChange.Commented, authorId, comment.Text, utcNow));

        return comment;
    }

    /// <summary>
    /// Completes an open task, also one on review, and raises <see cref="StaffTaskChangedDomainEvent"/> unless the system
    /// does it. For a repeating task, returns its next occurrence for the caller to save.
    /// </summary>
    /// <remarks>Who may close a task that needs a review is up to the caller; the assignee uses <see cref="SendToReview"/>.</remarks>
    /// <param name="completedByUserId">The user completing the task, or <see langword="null"/> for the system.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>
    /// The next occurrence, or <see langword="null"/> for a task that does not repeat; a failure if the task is already
    /// done or the user identifier is empty.
    /// </returns>
    public Result<StaffTask?> Complete(Guid? completedByUserId, DateTime utcNow)
    {
        if (Status == StaffTaskStatus.Done)
            return Result.Failure<StaffTask?>(DomainErrors.StaffTask.AlreadyDone);

        var actorResult = ValidateActor(completedByUserId);
        if (actorResult.IsFailure)
            return Result.Failure<StaffTask?>(actorResult.Error);

        Status = StaffTaskStatus.Done;
        CompletedAtUtc = utcNow;
        if (completedByUserId is { } userId)
            RaiseDomainEvent(new StaffTaskChangedDomainEvent(Id, StaffTaskChange.Completed, userId, null, utcNow));

        if (Recurrence == TaskRecurrence.None)
            return Result.Success<StaffTask?>(null);

        var next = new StaffTask(Guid.CreateVersion7(), AssigneeId, SetByUserId, null)
        {
            Title = Title,
            Description = Description,
            DueAtUtc = NextDueAfter(utcNow),
            Subject = Subject,
            Recurrence = Recurrence,
            Priority = Priority,
            NeedsReview = NeedsReview
        };
        next._watcherIds.AddRange(_watcherIds);
        next.RaiseDomainEvent(new StaffTaskAssignedDomainEvent(next.Id, AssigneeId, completedByUserId, next.DueAtUtc, utcNow));

        return Result.Success<StaffTask?>(next);
    }

    /// <summary>
    /// Reopens a done task, returning it to work. A task of the system goes on as an ordinary one, which only a person closes.
    /// </summary>
    /// <returns>A failure if the task is not done.</returns>
    public Result Reopen()
    {
        if (Status != StaffTaskStatus.Done)
            return Result.Failure(DomainErrors.StaffTask.NotDone);

        Status = StaffTaskStatus.InProgress;
        CompletedAtUtc = null;
        SourceId = null;

        return Result.Success();
    }

    /// <summary>
    /// Records that an open task is past its deadline and raises <see cref="StaffTaskOverdueDomainEvent"/>, once per
    /// deadline. A task on review is not overdue for its assignee.
    /// </summary>
    /// <returns>A failure if the task is done, not yet overdue, on review, or the assignee was already reminded.</returns>
    public Result MarkOverdue(DateTime utcNow)
    {
        if (Status == StaffTaskStatus.Done)
            return Result.Failure(DomainErrors.StaffTask.AlreadyDone);

        if (utcNow <= DueAtUtc || Status == StaffTaskStatus.OnReview)
            return Result.Failure(DomainErrors.StaffTask.NotOverdue);

        if (OverdueNotifiedAtUtc is not null)
            return Result.Failure(DomainErrors.StaffTask.OverdueAlreadyNotified);

        OverdueNotifiedAtUtc = utcNow;
        RaiseDomainEvent(new StaffTaskOverdueDomainEvent(Id, AssigneeId, DueAtUtc, utcNow));

        return Result.Success();
    }

    private static Result<StaffTask> Build(
        StaffTaskContent content, Guid assigneeId, Guid? setByUserId, Guid? sourceId, DateTime utcNow)
    {
        var assigneeResult = Guard.NotEmpty(assigneeId, DomainErrors.StaffTask.AssigneeIdEmpty);
        if (assigneeResult.IsFailure)
            return Result.Failure<StaffTask>(assigneeResult.Error);

        var task = new StaffTask(Guid.CreateVersion7(), assigneeId, setByUserId, sourceId);
        var contentResult = task.Apply(content, utcNow);

        return contentResult.IsSuccess ? task : Result.Failure<StaffTask>(contentResult.Error);
    }

    private Result Apply(StaffTaskContent content, DateTime utcNow)
    {
        var textResult = ValidateText(content.Title, content.Description);
        if (textResult.IsFailure)
            return Result.Failure(textResult.Error);

        if (content.DueAtUtc != DueAtUtc && content.DueAtUtc <= utcNow)
            return Result.Failure(DomainErrors.StaffTask.DueInPast);

        var recurrenceResult = Guard.DefinedEnum(content.Recurrence, DomainErrors.StaffTask.RecurrenceNotDefined);
        if (recurrenceResult.IsFailure)
            return Result.Failure(recurrenceResult.Error);

        var priorityResult = Guard.DefinedEnum(content.Priority, DomainErrors.StaffTask.PriorityNotDefined);
        if (priorityResult.IsFailure)
            return Result.Failure(priorityResult.Error);

        List<Guid> watcherIds = [.. (content.WatcherIds ?? []).Distinct()];
        if (watcherIds.Contains(Guid.Empty))
            return Result.Failure(DomainErrors.StaffTask.WatcherIdEmpty);

        if (watcherIds.Count > MaxWatchers)
            return Result.Failure(DomainErrors.StaffTask.TooManyWatchers);

        (Title, Description) = textResult.Value;
        Subject = content.Subject;
        Recurrence = content.Recurrence;
        Priority = content.Priority;
        NeedsReview = content.NeedsReview;
        if (!_watcherIds.SequenceEqual(watcherIds))
        {
            _watcherIds.Clear();
            _watcherIds.AddRange(watcherIds);
        }

        if (content.DueAtUtc != DueAtUtc)
        {
            DueAtUtc = content.DueAtUtc;
            OverdueNotifiedAtUtc = null;
        }

        return Result.Success();
    }

    private void TellWatchers(List<Guid> watcherIds, Guid? addedByUserId, DateTime utcNow)
    {
        if (addedByUserId is not { } userId)
            return;

        foreach (var watcherId in watcherIds)
            RaiseDomainEvent(new StaffTaskWatchedDomainEvent(Id, watcherId, userId, utcNow));
    }

    private DateTime NextDueAfter(DateTime utcNow)
    {
        var due = DueAtUtc;

        do
        {
            due = Recurrence switch
            {
                TaskRecurrence.Daily => due.AddDays(1),
                TaskRecurrence.Weekly => due.AddDays(7),
                _ => due.AddMonths(1)
            };
        }
        while (due <= utcNow);

        return due;
    }

    private static Result ValidateActor(Guid? userId) =>
        userId is { } id ? Guard.NotEmpty(id, DomainErrors.StaffTask.UserIdEmpty) : Result.Success();

    private static Result<(string Title, string? Description)> ValidateText(string? title, string? description)
    {
        var titleResult = Guard.RequiredText(title, MaxTitleLength, DomainErrors.StaffTask.TitleEmpty, DomainErrors.StaffTask.TitleTooLong);
        if (titleResult.IsFailure)
            return Result.Failure<(string, string?)>(titleResult.Error);

        var descriptionResult = Guard.OptionalText(description, MaxDescriptionLength, DomainErrors.StaffTask.DescriptionTooLong);
        if (descriptionResult.IsFailure)
            return Result.Failure<(string, string?)>(descriptionResult.Error);

        return Result.Success((titleResult.Value, descriptionResult.Value));
    }
}
