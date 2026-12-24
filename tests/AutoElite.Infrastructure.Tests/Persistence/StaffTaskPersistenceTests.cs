using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.StaffTasks;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class StaffTaskPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _now = FixedClock.Default.UtcNow;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private async Task SaveAsync(TestCurrentUser author, params object[] records)
    {
        await using var context = database.CreateContext(author, FixedClock.Default);
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    private static StaffTask NewTask(
        User assignee,
        DateTime dueAtUtc,
        EntityReference? subject = null,
        TaskRecurrence recurrence = TaskRecurrence.None,
        DateTime? createdAtUtc = null,
        string title = "Перезвонить клиенту",
        Guid? setByUserId = null) =>
        StaffTask.Create(
                new StaffTaskContent(title, "Уточнить удобное время занятий", dueAtUtc, subject, recurrence),
                assignee.Id, setByUserId, createdAtUtc ?? _now)
            .Value;

    [Fact]
    public async Task Save_RecurringTaskCompleted_StoresItAndTheNextOccurrence()
    {
        var assignee = TrainingRecords.Person("Орлова");
        var subject = EntityReference.Create(EntityKind.Lead, Guid.CreateVersion7()).Value;
        var task = NewTask(assignee, _now.AddDays(1), subject, TaskRecurrence.Weekly);
        await SaveAsync(TestCurrentUser.System, assignee, task);
        StaffTask? next;

        await using (var context = database.CreateContext())
        {
            var tracked = await new StaffTaskRepository(context).GetByIdAsync(task.Id, CancellationToken);
            next = tracked!.Complete(assignee.Id, _now.AddHours(2)).Value;
            new StaffTaskRepository(context).Add(next!);
            await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
        }

        await using var reader = database.CreateContext();
        var repository = new StaffTaskRepository(reader);
        var done = await repository.GetByIdAsync(task.Id, CancellationToken);
        var loadedNext = await repository.GetByIdAsync(next!.Id, CancellationToken);
        done!.Status.Should().Be(StaffTaskStatus.Done);
        done.CompletedAtUtc.Should().Be(_now.AddHours(2));
        done.Subject.Should().Be(subject);
        loadedNext!.Status.Should().Be(StaffTaskStatus.New);
        loadedNext.Subject.Should().Be(subject);
        loadedNext.Recurrence.Should().Be(TaskRecurrence.Weekly);
        loadedNext.DueAtUtc.Should().Be(next.DueAtUtc);
    }

    [Fact]
    public async Task GetOverdueToRemind_ReturnsOpenOverdueTasksNotRemindedYet_EarliestFirst()
    {
        // Years before the other tests of the class, so that their tasks are not overdue at this time.
        var createdAt = new DateTime(2020, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        var checkedAt = createdAt.AddDays(10);
        var assignee = TrainingRecords.Person("Орлова");
        var earliest = NewTask(assignee, createdAt.AddDays(2), createdAtUtc: createdAt);
        var later = NewTask(assignee, createdAt.AddDays(3), createdAtUtc: createdAt);
        var reminded = NewTask(assignee, createdAt.AddDays(1), createdAtUtc: createdAt);
        reminded.MarkOverdue(createdAt.AddDays(1).AddHours(1)).IsSuccess.Should().BeTrue();
        var done = NewTask(assignee, createdAt.AddDays(1), createdAtUtc: createdAt);
        done.Complete(null, createdAt.AddHours(1)).IsSuccess.Should().BeTrue();
        var notYetDue = NewTask(assignee, checkedAt.AddDays(1), createdAtUtc: createdAt);
        await SaveAsync(TestCurrentUser.System, assignee, earliest, later, reminded, done, notYetDue);
        await using var context = database.CreateContext();
        var repository = new StaffTaskRepository(context);

        var all = await repository.GetOverdueToRemindAsync(checkedAt, 10, CancellationToken);
        var first = await repository.GetOverdueToRemindAsync(checkedAt, 1, CancellationToken);

        all.Select(task => task.Id).Should().Equal(earliest.Id, later.Id);
        first.Select(task => task.Id).Should().Equal(earliest.Id);
    }

    [Fact]
    public async Task Queries_ReadTheListAndTheCard()
    {
        var branch = TrainingRecords.NewBranch();
        var author = TrainingRecords.Person("Белова", "Анна", null);
        var assignee = User.Create(
                FullName.Create("Орлова", "Мария", null).Value, Email.Create($"{Guid.NewGuid():N}@example.com").Value,
                null, branch.Id, _now)
            .Value;
        var subject = EntityReference.Create(EntityKind.Lead, Guid.CreateVersion7()).Value;
        var soon = NewTask(assignee, _now.AddHours(1), subject, title: "Срочно", setByUserId: author.Id);
        var later = NewTask(assignee, _now.AddDays(2), title: "Позже", setByUserId: author.Id);
        var started = NewTask(assignee, _now.AddDays(1), title: "В работе");
        started.Start().IsSuccess.Should().BeTrue();
        await SaveAsync(TestCurrentUser.System, branch, author, assignee);
        await SaveAsync(new TestCurrentUser { UserId = author.Id }, soon, later, started);
        await using var context = database.CreateContext();
        var queries = new StaffTaskQueries(context);
        var all = new PageRequest(1, 20);
        var everyone = new StaffTaskReader(Guid.CreateVersion7(), DataScope.SchoolWide);

        async Task<IEnumerable<Guid>> IdsAsync(StaffTaskListFilter filter, StaffTaskReader? reader = null, PageRequest? page = null) =>
            (await queries.GetListAsync(filter, reader ?? everyone, page ?? all, CancellationToken))
                .Items.Select(item => item.Id);

        var mine = new StaffTaskListFilter(assignee.Id, null, null, null);
        (await IdsAsync(mine)).Should().Equal(soon.Id, started.Id, later.Id);
        (await IdsAsync(mine, page: new PageRequest(2, 2))).Should().Equal(later.Id);
        (await IdsAsync(mine with { Status = StaffTaskStatus.InProgress })).Should().Equal(started.Id);
        (await IdsAsync(mine with { OverdueBeforeUtc = _now.AddHours(2) })).Should().Equal(soon.Id);
        (await IdsAsync(mine with { Subject = subject })).Should().Equal(soon.Id);
        (await IdsAsync(mine, everyone with { ManagedScope = DataScope.ForBranch(branch.Id) })).Should().HaveCount(3);
        (await IdsAsync(mine, everyone with { ManagedScope = DataScope.ForBranch(Guid.CreateVersion7()) })).Should().BeEmpty();
        var item = (await queries.GetListAsync(mine, everyone, all, CancellationToken)).Items[0];
        item.AssigneeName.Should().Be("Орлова Мария");
        item.Subject.Should().Be(subject);
        var card = await queries.GetDetailsAsync(later.Id, CancellationToken);
        card!.Subject.Should().BeNull();
        card.AssigneeBranchId.Should().Be(branch.Id);
        card.Description.Should().Be("Уточнить удобное время занятий");
        card.CreatedByName.Should().Be("Белова Анна");
        card.CreatedAtUtc.Should().Be(_now);
        (await queries.GetDetailsAsync(Guid.CreateVersion7(), CancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task Queries_ViewsCountsCommentsAndNamesOfTheSubject()
    {
        var author = TrainingRecords.Person("Белова", "Анна", null);
        var assignee = TrainingRecords.Person("Орлова", "Мария", null);
        var watcher = TrainingRecords.Person("Кузнецов", "Пётр", null);
        await SaveAsync(TestCurrentUser.System, author, assignee, watcher);
        StaffTask Task(string title, User forWhom, DateTime dueAtUtc) =>
            StaffTask.Create(
                    new StaffTaskContent(
                        title, null, dueAtUtc, EntityReference.Create(EntityKind.User, watcher.Id).Value,
                        Priority: TaskPriority.Urgent, NeedsReview: true, WatcherIds: [watcher.Id]),
                    forWhom.Id, author.Id, _now)
                .Value;
        var first = Task("Договор с автодромом", assignee, _now.AddHours(1));
        first.AddComment(assignee.Id, "Отправила документы", _now.AddMinutes(5));
        var second = Task("Свой план", author, _now.AddDays(1));
        var done = Task("Старое", assignee, _now.AddDays(1));
        done.Complete(author.Id, _now.AddMinutes(1));
        await SaveAsync(TestCurrentUser.System, first, second, done);

        await using (var writer = database.CreateContext())
        {
            var tracked = await new StaffTaskRepository(writer).GetByIdAsync(first.Id, CancellationToken);
            tracked!.AddComment(author.Id, "Проверю вечером", _now.AddMinutes(10)).IsSuccess.Should().BeTrue();
            await new UnitOfWork(writer).SaveChangesAsync(CancellationToken);
        }

        await using var context = database.CreateContext();
        var queries = new StaffTaskQueries(context);
        async Task<IReadOnlyList<StaffTaskListItem>> ListAsync(User reader, StaffTaskView view, bool openOnly = true) =>
            (await queries.GetListAsync(
                new StaffTaskListFilter(null, null, null, null, view, openOnly), new StaffTaskReader(reader.Id, null),
                new PageRequest(1, 20), CancellationToken)).Items;

        (await ListAsync(assignee, StaffTaskView.All)).Select(item => item.Id).Should().Equal(first.Id);
        (await ListAsync(author, StaffTaskView.Mine)).Select(item => item.Id).Should().Equal(second.Id);
        (await ListAsync(author, StaffTaskView.SetByMe)).Select(item => item.Id).Should().Equal(first.Id, second.Id);
        (await ListAsync(watcher, StaffTaskView.Watched, openOnly: false)).Should().HaveCount(3);
        (await ListAsync(TrainingRecords.Person("Чужой"), StaffTaskView.All)).Should().BeEmpty();
        var item = (await ListAsync(assignee, StaffTaskView.Mine)).Single();
        item.CommentCount.Should().Be(2);
        item.FileCount.Should().Be(0);
        item.SubjectName.Should().Be("Кузнецов Пётр");
        item.IsSetBySystem.Should().BeFalse();
        item.Priority.Should().Be(TaskPriority.Urgent);
        (await queries.GetCountsAsync(new StaffTaskReader(author.Id, null), _now.AddHours(2), CancellationToken))
            .Should().Be(new StaffTaskCounts(2, 1, 2, 0, 0));
        (await queries.GetCountsAsync(new StaffTaskReader(assignee.Id, null), _now.AddHours(2), CancellationToken))
            .Should().Be(new StaffTaskCounts(1, 1, 0, 0, 1));
        (await queries.GetCountsAsync(new StaffTaskReader(Guid.CreateVersion7(), null), _now, CancellationToken))
            .Should().Be(new StaffTaskCounts(0, 0, 0, 0, 0));
        var card = await queries.GetDetailsAsync(first.Id, CancellationToken);
        card!.Comments.Select(comment => comment.AuthorName).Should().Equal("Орлова Мария", "Белова Анна");
        card.Watchers.Should().Equal(new StaffTaskPerson(watcher.Id, "Кузнецов Пётр"));
        card.CreatedByName.Should().Be("Белова Анна");
    }

    [Fact]
    public async Task SystemTasks_OneOpenForARecord_FoundByTheKindOfTheSubject()
    {
        var assignee = TrainingRecords.Person("Орлова");
        await SaveAsync(TestCurrentUser.System, assignee);
        var sourceId = Guid.CreateVersion7();
        StaffTask Task() => StaffTask.CreateForSource(
            new StaffTaskContent("Продлить", null, _now.AddDays(1), EntityReference.Create(EntityKind.User, assignee.Id).Value),
            assignee.Id, sourceId, _now).Value;
        var done = Task();
        done.Complete(null, _now);
        var open = Task();
        await SaveAsync(TestCurrentUser.System, done, open);

        await using var context = database.CreateContext();
        var repository = new StaffTaskRepository(context);
        (await repository.GetOpenOfSystemAsync(EntityKind.User, CancellationToken))
            .Where(task => task.SourceId == sourceId).Select(task => task.Id).Should().Equal(open.Id);
        (await repository.GetOpenOfSystemAsync(EntityKind.Vehicle, CancellationToken))
            .Should().NotContain(task => task.SourceId == sourceId);
        await FluentActions.Awaiting(() => SaveAsync(TestCurrentUser.System, Task())).Should().ThrowAsync<Exception>();
    }
}
