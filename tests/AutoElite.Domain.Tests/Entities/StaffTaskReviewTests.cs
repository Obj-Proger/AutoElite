namespace AutoElite.Domain.Tests.Entities;

/// <summary>The check of a task before it is closed, its comments and watchers, and the tasks of the system.</summary>
public class StaffTaskReviewTests
{
    private static readonly DateTime _now = new(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _due = _now.AddDays(3);
    private static readonly Guid _authorId = Guid.CreateVersion7();
    private static readonly Guid _assigneeId = Guid.CreateVersion7();
    private static readonly Guid _watcherId = Guid.CreateVersion7();

    private static StaffTask NewTask(bool needsReview = true, TaskRecurrence recurrence = TaskRecurrence.None)
    {
        var task = StaffTask.Create(
            new StaffTaskContent(
                "Agree on the ground", null, _due, null, recurrence, TaskPriority.High, needsReview, [_watcherId]),
            _assigneeId, _authorId, _now).Value;
        task.ClearDomainEvents();

        return task;
    }

    [Fact]
    public void Create_WithWatchers_TellsThem()
    {
        var task = StaffTask.Create(
            new StaffTaskContent("Task", null, _due, WatcherIds: [_watcherId, _watcherId]), _assigneeId, _authorId, _now).Value;

        task.WatcherIds.Should().Equal(_watcherId);
        task.SetByUserId.Should().Be(_authorId);
        task.DomainEvents.OfType<StaffTaskWatchedDomainEvent>().Should().ContainSingle()
            .Which.WatcherId.Should().Be(_watcherId);
    }

    [Fact]
    public void Create_InvalidPriorityOrWatchers_Fails()
    {
        Error Create(StaffTaskContent content) => StaffTask.Create(content, _assigneeId, _authorId, _now).Error;
        var content = new StaffTaskContent("Task", null, _due);

        Create(content with { Priority = 0 }).Should().Be(DomainErrors.StaffTask.PriorityNotDefined);
        Create(content with { WatcherIds = [Guid.Empty] }).Should().Be(DomainErrors.StaffTask.WatcherIdEmpty);
        Create(content with { WatcherIds = [.. Enumerable.Range(0, StaffTask.MaxWatchers + 1).Select(_ => Guid.CreateVersion7())] })
            .Should().Be(DomainErrors.StaffTask.TooManyWatchers);
    }

    [Fact]
    public void UpdateDetails_TellsOnlyTheNewWatchers()
    {
        var task = NewTask();
        var added = Guid.CreateVersion7();

        var result = task.UpdateDetails(
            new StaffTaskContent("Task", null, _due, WatcherIds: [_watcherId, added]), _authorId, _now);

        result.IsSuccess.Should().BeTrue();
        task.Priority.Should().Be(TaskPriority.Normal);
        task.NeedsReview.Should().BeFalse();
        task.DomainEvents.OfType<StaffTaskWatchedDomainEvent>().Should().ContainSingle().Which.WatcherId.Should().Be(added);
    }

    [Fact]
    public void Review_SentReturnedSentAndClosed()
    {
        var task = NewTask();

        task.SendToReview(_assigneeId, _now).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(StaffTaskStatus.OnReview);
        task.SendToReview(_assigneeId, _now).Error.Should().Be(DomainErrors.StaffTask.AlreadyOnReview);
        task.ReturnToWork(_authorId, " The price is missing ", _now).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(StaffTaskStatus.InProgress);
        task.Comments.Should().ContainSingle().Which.Text.Should().Be("The price is missing");
        task.ReturnToWork(_authorId, null, _now).Error.Should().Be(DomainErrors.StaffTask.NotOnReview);
        task.SendToReview(_assigneeId, _now).IsSuccess.Should().BeTrue();
        task.Complete(_authorId, _now).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(StaffTaskStatus.Done);
        task.DomainEvents.OfType<StaffTaskChangedDomainEvent>().Select(change => change.Change).Should().Equal(
            StaffTaskChange.SentToReview, StaffTaskChange.Returned, StaffTaskChange.SentToReview, StaffTaskChange.Completed);
    }

    [Fact]
    public void SendToReview_TaskClosedWithoutACheck_Fails() =>
        NewTask(needsReview: false).SendToReview(_assigneeId, _now).Error.Should().Be(DomainErrors.StaffTask.ReviewNotNeeded);

    [Fact]
    public void OnReview_IsNotOverdue_AndStartsAnewForAnotherAssignee()
    {
        var task = NewTask();
        task.SendToReview(_assigneeId, _now);

        task.MarkOverdue(_due.AddDays(1)).Error.Should().Be(DomainErrors.StaffTask.NotOverdue);
        task.Reassign(Guid.CreateVersion7(), _authorId, _now).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(StaffTaskStatus.New);
    }

    [Fact]
    public void Complete_RepeatingTask_NextKeepsItsPeopleAndSettings()
    {
        var task = NewTask(recurrence: TaskRecurrence.Weekly);

        var next = task.Complete(_authorId, _now).Value!;

        next.SetByUserId.Should().Be(_authorId);
        next.WatcherIds.Should().Equal(_watcherId);
        next.Priority.Should().Be(TaskPriority.High);
        next.NeedsReview.Should().BeTrue();
        next.Comments.Should().BeEmpty();
    }

    [Theory]
    [InlineData("  ", "StaffTask.CommentEmpty")]
    [InlineData(null, "StaffTask.CommentEmpty")]
    public void AddComment_WithoutText_Fails(string? text, string code) =>
        NewTask().AddComment(_assigneeId, text, _now).Error.Code.Should().Be(code);

    [Fact]
    public void AddComment_TooLong_Fails() =>
        NewTask().AddComment(_assigneeId, new string('a', StaffTaskComment.MaxTextLength + 1), _now)
            .Error.Should().Be(DomainErrors.StaffTask.CommentTooLong);

    [Fact]
    public void AddComment_ToADoneTask_IsKeptAndTold()
    {
        var task = NewTask(needsReview: false);
        task.Complete(_assigneeId, _now);

        var comment = task.AddComment(_assigneeId, "The paper is in the office", _now).Value;

        task.Comments.Should().Equal(comment);
        task.DomainEvents.OfType<StaffTaskChangedDomainEvent>().Last().Should().Be(new StaffTaskChangedDomainEvent(
            task.Id, StaffTaskChange.Commented, _assigneeId, "The paper is in the office", _now));
    }

    [Fact]
    public void SystemTask_IsSetAndClosedQuietly_AndBecomesOrdinaryWhenReopened()
    {
        var sourceId = Guid.CreateVersion7();
        var task = StaffTask.CreateForSource(new StaffTaskContent("Renew", null, _due), _assigneeId, sourceId, _now).Value;

        task.SetByUserId.Should().BeNull();
        task.SourceId.Should().Be(sourceId);
        task.Complete(null, _now).IsSuccess.Should().BeTrue();
        task.DomainEvents.Should().BeEmpty();
        task.Reopen().IsSuccess.Should().BeTrue();
        task.SourceId.Should().BeNull();
        StaffTask.CreateForSource(new StaffTaskContent("Renew", null, _due), _assigneeId, Guid.Empty, _now)
            .Error.Should().Be(DomainErrors.StaffTask.SourceIdEmpty);
    }
}
