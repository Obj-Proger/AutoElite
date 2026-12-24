using AutoElite.Application.Notifications.StaffTasks;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.StaffTasks.CompleteStaffTask;
using AutoElite.Application.StaffTasks.CreateStaffTask;
using AutoElite.Application.StaffTasks.UpdateStaffTask;
using AutoElite.Application.Tests.Notifications;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.Events;

namespace AutoElite.Application.Tests.StaffTasks;

/// <summary>Who may do what with a task, and who is told of it.</summary>
public class StaffTaskTeamworkTests
{
    private static readonly DateTime _due = TestData.Now.AddDays(2);

    private readonly NotificationFixture _fixture = new();
    private readonly FakeStaffTaskRepository _tasks = new();
    private readonly User _manager;
    private readonly User _instructor;
    private readonly User _watcher;
    private readonly FakeCurrentUser _managerCaller;
    private readonly FakeCurrentUser _instructorCaller;
    private readonly FakeCurrentUser _watcherCaller;
    private readonly FakeUserRoleRepository _roles;

    public StaffTaskTeamworkTests()
    {
        _roles = new FakeUserRoleRepository(_fixture.Users);
        (_manager, _managerCaller) = Seed("manager@example.com", UserRole.Manager);
        (_instructor, _instructorCaller) = Seed("instructor@example.com", UserRole.DrivingInstructor);
        (_watcher, _watcherCaller) = Seed("watcher@example.com", UserRole.TheoryInstructor);
    }

    private (User User, FakeCurrentUser Caller) Seed(string email, UserRole role)
    {
        var user = _fixture.SeedUser(email, _fixture.Branch.Id);
        _roles.Seed(user.Id, role);

        return (user, new FakeCurrentUser { UserId = user.Id, BranchId = user.BranchId, Roles = new HashSet<UserRole> { role } });
    }

    private StaffTask SeedTask(bool needsReview = true, Guid? authorId = null)
    {
        var task = StaffTask.Create(
            new StaffTaskContent("Check the car", null, _due, NeedsReview: needsReview, WatcherIds: [_watcher.Id]),
            _instructor.Id, authorId ?? _manager.Id, TestData.Now).Value;
        task.ClearDomainEvents();
        _tasks.Seed(task);

        return task;
    }

    private StaffTaskAccess Access(FakeCurrentUser caller) => new(_tasks, _fixture.Users, caller);

    private TaskAssignees Assignees(FakeCurrentUser caller) => new(_fixture.Users, _roles, caller);

    private Task<Result<Guid>> Create(CreateStaffTaskCommand command, FakeCurrentUser caller) =>
        new CreateStaffTaskCommandHandler(
                _tasks, Assignees(caller), new TaskSubjects(new FakeEntityReferences()), caller, TestData.Clock())
            .Handle(command, TestContext.Current.CancellationToken);

    private Task<Result> Complete(StaffTask task, FakeCurrentUser caller) =>
        new CompleteStaffTaskCommandHandler(Access(caller), _tasks, caller, TestData.Clock())
            .Handle(new CompleteStaffTaskCommand(task.Id), TestContext.Current.CancellationToken);

    private Task<Result> Return(StaffTask task, FakeCurrentUser caller) =>
        new ReturnStaffTaskCommandHandler(Access(caller), caller, TestData.Clock())
            .Handle(new ReturnStaffTaskCommand(task.Id, "The left mirror"), TestContext.Current.CancellationToken);

    private Task<Result<Guid>> Comment(StaffTask task, FakeCurrentUser caller) =>
        new AddStaffTaskCommentCommandHandler(Access(caller), caller, TestData.Clock())
            .Handle(new AddStaffTaskCommentCommand(task.Id, "Done by noon"), TestContext.Current.CancellationToken);

    private Task Tell(StaffTask task) =>
        new NotifyWhenStaffTaskChangedHandler(_tasks, _fixture.Users, _fixture.CreateNotifier())
            .Handle(task.DomainEvents.OfType<StaffTaskChangedDomainEvent>().Last(), TestContext.Current.CancellationToken);

    private static CreateStaffTaskCommand NewTask(Guid assigneeId, params Guid[] watcherIds) =>
        new("Wash the car", null, assigneeId, _due, null, null, TaskRecurrence.None, WatcherIds: watcherIds);

    [Fact]
    public async Task Create_ByAnInstructor_OnlyForThemselves()
    {
        (await Create(NewTask(_instructor.Id), _instructorCaller)).IsSuccess.Should().BeTrue();
        (await Create(NewTask(_manager.Id), _instructorCaller)).Error.Should().Be(ApplicationErrors.StaffTask.OnlyForYourself);

        _tasks.Items.Should().ContainSingle().Which.SetByUserId.Should().Be(_instructor.Id);
    }

    [Fact]
    public async Task Create_WatchersMustBeStaff()
    {
        var student = _fixture.SeedUser("student@example.com", _fixture.Branch.Id);
        _roles.Seed(student.Id, UserRole.Student);

        (await Create(NewTask(_instructor.Id, student.Id), _managerCaller)).Error
            .Should().Be(ApplicationErrors.StaffTask.WatcherNotStaff);
        (await Create(NewTask(_instructor.Id, _watcher.Id), _managerCaller)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Update_AWatcherWhoLeft_DoesNotStandInTheWay()
    {
        var task = SeedTask();
        _watcher.Deactivate(TestData.Now);

        var result = await new UpdateStaffTaskCommandHandler(
                Access(_managerCaller), new TaskSubjects(new FakeEntityReferences()), Assignees(_managerCaller), _managerCaller,
                TestData.Clock())
            .Handle(
                new UpdateStaffTaskCommand(
                    task.Id, "Check both cars", null, _due, null, null, Priority: TaskPriority.Urgent, WatcherIds: [_watcher.Id]),
                TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        task.Title.Should().Be("Check both cars");
        task.Priority.Should().Be(TaskPriority.Urgent);
    }

    [Fact]
    public async Task Complete_TaskToCheck_GoesToReviewAndIsClosedByTheAuthor()
    {
        var task = SeedTask();

        (await Complete(task, _instructorCaller)).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(StaffTaskStatus.OnReview);
        (await Return(task, _instructorCaller)).Error.Should().Be(ApplicationErrors.Auth.Forbidden);
        (await Return(task, _managerCaller)).IsSuccess.Should().BeTrue();
        task.Status.Should().Be(StaffTaskStatus.InProgress);
        (await Complete(task, _instructorCaller)).IsSuccess.Should().BeTrue();
        (await Complete(task, _managerCaller)).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(StaffTaskStatus.Done);
    }

    [Fact]
    public async Task Complete_OwnTaskToCheck_IsClosedAtOnce()
    {
        var task = SeedTask(authorId: _instructor.Id);

        (await Complete(task, _instructorCaller)).IsSuccess.Should().BeTrue();

        task.Status.Should().Be(StaffTaskStatus.Done);
    }

    [Fact]
    public async Task Watcher_CommentsButDoesNotWork()
    {
        var task = SeedTask();

        (await Comment(task, _watcherCaller)).IsSuccess.Should().BeTrue();
        (await Complete(task, _watcherCaller)).Error.Should().Be(ApplicationErrors.Auth.Forbidden);
        await Tell(task);

        _fixture.Notifications.Items.Select(item => item.RecipientId).Should().BeEquivalentTo([_manager.Id, _instructor.Id]);
        _fixture.Notifications.Items.Should().OnlyContain(item => item.Type == NotificationType.TaskChanged);
        _fixture.Notifications.Items[0].Body.Should().Contain("Done by noon").And.Contain("Check the car");
    }

    [Fact]
    public async Task Stranger_DoesNotSeeTheTask()
    {
        var task = SeedTask();
        var (_, stranger) = Seed("stranger@example.com", UserRole.DrivingInstructor);

        (await Comment(task, stranger)).Error.Should().Be(ApplicationErrors.NotFound<StaffTask>());
    }

    [Fact]
    public async Task Watched_TellsTheNewWatchersButNotTheAssignee()
    {
        var task = SeedTask();

        foreach (var userId in new[] { _watcher.Id, _instructor.Id, _manager.Id })
        {
            await new NotifyWhenStaffTaskWatchedHandler(
                    _tasks, new StaffTaskNotices(_fixture.Users, _fixture.CreateLocalTimes()), _fixture.CreateNotifier())
                .Handle(
                    new StaffTaskWatchedDomainEvent(task.Id, userId, _manager.Id, TestData.Now), TestContext.Current.CancellationToken);
        }

        _fixture.Notifications.Items.Should().ContainSingle().Which.RecipientId.Should().Be(_watcher.Id);
    }
}
