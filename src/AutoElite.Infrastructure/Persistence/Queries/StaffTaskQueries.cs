using AutoElite.Application.Common.Pagination;
using AutoElite.Application.StaffTasks;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads staff tasks with the names of their assignee and author, without tracking.</summary>
internal sealed class StaffTaskQueries(AutoEliteDbContext dbContext) : IStaffTaskQueries
{
    /// <inheritdoc />
    public async Task<PagedList<StaffTaskListItem>> GetListAsync(
        StaffTaskListFilter filter, StaffTaskReader reader, PageRequest page, CancellationToken cancellationToken = default)
    {
        var rows = InView(VisibleTo(reader), filter.View, reader.UserId);

        if (filter.AssigneeId is { } assigneeId)
            rows = rows.Where(row => row.AssigneeId == assigneeId);

        if (filter.Status is { } status)
            rows = rows.Where(row => row.Status == status);

        if (filter.OpenOnly)
            rows = rows.Where(row => row.Status != StaffTaskStatus.Done);

        if (filter.OverdueBeforeUtc is { } overdueBeforeUtc)
            rows = rows.Where(row => row.Status != StaffTaskStatus.Done && row.DueAtUtc < overdueBeforeUtc);

        if (filter.Subject is { } subject)
        {
            var (kind, id) = (subject.Kind, subject.Id);
            rows = rows.Where(row => row.SubjectId == id && row.SubjectKind == kind);
        }

        // The open tasks go by their term; of the done ones the last matter most.
        var ordered = filter.Status == StaffTaskStatus.Done
            ? rows.OrderByDescending(row => row.CompletedAtUtc)
            : rows.OrderBy(row => row.DueAtUtc);
        var (found, totalCount) = await ordered
            .ThenBy(row => row.Id)
            .ReadPageAsync(page, cancellationToken);
        var names = await SubjectNames.ReadAsync(dbContext, found.Select(Subject), cancellationToken);

        return new PagedList<StaffTaskListItem>(
            [
                .. found.Select(row => new StaffTaskListItem(
                    row.Id, row.Title, row.AssigneeId, AssigneeName(row), row.DueAtUtc, row.Status, row.Priority, row.Recurrence,
                    row.NeedsReview, row.AuthorId is null, Subject(row), NameOf(names, Subject(row)), row.CommentCount,
                    row.FileCount))
            ],
            page,
            totalCount);
    }

    /// <inheritdoc />
    public async Task<StaffTaskCounts> GetCountsAsync(
        StaffTaskReader reader, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var userId = reader.UserId;

        return await VisibleTo(reader)
            .Where(row => row.Status != StaffTaskStatus.Done)
            .GroupBy(_ => 1)
            .Select(tasks => new StaffTaskCounts(
                tasks.Count(),
                tasks.Count(row => row.AssigneeId == userId),
                tasks.Count(row => row.AuthorId == userId),
                tasks.Count(row => row.WatcherIds.Contains(userId)),
                tasks.Count(row => row.AssigneeId == userId && row.DueAtUtc < utcNow)))
            .FirstOrDefaultAsync(cancellationToken) ?? new StaffTaskCounts(0, 0, 0, 0, 0);
    }

    /// <inheritdoc />
    public async Task<StaffTaskDetails?> GetDetailsAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        var row = await Rows().FirstOrDefaultAsync(found => found.Id == taskId, cancellationToken);
        if (row is null)
            return null;

        var comments = await (
            from task in dbContext.Set<StaffTask>().AsNoTracking()
            from comment in task.Comments
            join author in dbContext.Set<User>() on comment.AuthorId equals author.Id
            where task.Id == taskId
            orderby comment.WrittenAtUtc, comment.Id
            select new
            {
                comment.Id,
                comment.AuthorId,
                author.FullName.LastName,
                author.FullName.FirstName,
                author.FullName.MiddleName,
                comment.Text,
                comment.WrittenAtUtc
            }).ToListAsync(cancellationToken);
        var watchers = await dbContext.Set<User>().AsNoTracking()
            .Where(user => row.WatcherIds.Contains(user.Id))
            .OrderBy(user => user.FullName.LastName)
            .ThenBy(user => user.FullName.FirstName)
            .Select(user => new { user.Id, user.FullName.LastName, user.FullName.FirstName, user.FullName.MiddleName })
            .ToListAsync(cancellationToken);
        var names = await SubjectNames.ReadAsync(dbContext, [Subject(row)], cancellationToken);

        return new StaffTaskDetails(
            row.Id, row.Title, row.Description, row.AssigneeId, AssigneeName(row), row.AssigneeBranchId, row.DueAtUtc, row.Status,
            row.Priority, row.Recurrence, row.NeedsReview, Subject(row), NameOf(names, Subject(row)), row.CompletedAtUtc,
            row.CreatedAtUtc, row.AuthorId, PersonNames.Format(row.AuthorLastName, row.AuthorFirstName, row.AuthorMiddleName),
            [
                .. watchers.Select(user => new StaffTaskPerson(
                    user.Id, PersonNames.Format(user.LastName, user.FirstName, user.MiddleName)!))
            ],
            [
                .. comments.Select(comment => new StaffTaskCommentItem(
                    comment.Id, comment.AuthorId, PersonNames.Format(comment.LastName, comment.FirstName, comment.MiddleName)!,
                    comment.Text, comment.WrittenAtUtc))
            ],
            StaffTaskRights.None);
    }

    private static string? NameOf(IReadOnlyDictionary<EntityReference, string> names, EntityReference? subject) =>
        subject is null ? null : names.GetValueOrDefault(subject);

    private static string AssigneeName(TaskRow row) =>
        PersonNames.Format(row.AssigneeLastName, row.AssigneeFirstName, row.AssigneeMiddleName)!;

    /// <summary>Rebuilds the subject from its columns, which are both empty when there is none.</summary>
    private static EntityReference? Subject(TaskRow row) =>
        row is { SubjectKind: { } kind, SubjectId: { } id } ? EntityReference.Create(kind, id).Value : null;

    /// <summary>The tasks the reader does, set or follows, and those of the staff they manage.</summary>
    private IQueryable<TaskRow> VisibleTo(StaffTaskReader reader)
    {
        var rows = Rows();
        if (reader.ManagedScope is { IsSchoolWide: true })
            return rows;

        var userId = reader.UserId;
        if (reader.ManagedScope is not { BranchIds: var branchIds })
            return rows.Where(row => row.AssigneeId == userId || row.AuthorId == userId || row.WatcherIds.Contains(userId));

        return rows.Where(row => row.AssigneeId == userId || row.AuthorId == userId || row.WatcherIds.Contains(userId)
            || row.AssigneeBranchId == null || branchIds.Contains(row.AssigneeBranchId.Value));
    }

    private static IQueryable<TaskRow> InView(IQueryable<TaskRow> rows, StaffTaskView view, Guid userId) => view switch
    {
        StaffTaskView.Mine => rows.Where(row => row.AssigneeId == userId),
        StaffTaskView.SetByMe => rows.Where(row => row.AuthorId == userId),
        StaffTaskView.Watched => rows.Where(row => row.WatcherIds.Contains(userId)),
        _ => rows
    };

    /// <summary>The tasks with their assignee and author; the subject is read as nullable columns.</summary>
    private IQueryable<TaskRow> Rows() =>
        from task in dbContext.Set<StaffTask>().AsNoTracking()
        join assignee in dbContext.Set<User>() on task.AssigneeId equals assignee.Id
        join author in dbContext.Set<User>() on task.SetByUserId equals (Guid?)author.Id into authors
        from author in authors.DefaultIfEmpty()
        select new TaskRow
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            AssigneeId = task.AssigneeId,
            AssigneeLastName = assignee.FullName.LastName,
            AssigneeFirstName = assignee.FullName.FirstName,
            AssigneeMiddleName = assignee.FullName.MiddleName,
            AssigneeBranchId = assignee.BranchId,
            DueAtUtc = task.DueAtUtc,
            Status = task.Status,
            Priority = task.Priority,
            Recurrence = task.Recurrence,
            NeedsReview = task.NeedsReview,
            WatcherIds = task.WatcherIds,
            CommentCount = task.Comments.Count,
            FileCount = dbContext.Set<Document>()
                .Count(document => document.Owner.Kind == EntityKind.StaffTask && document.Owner.Id == task.Id),
            SubjectKind = (EntityKind?)task.Subject!.Kind,
            SubjectId = (Guid?)task.Subject!.Id,
            CompletedAtUtc = task.CompletedAtUtc,
            CreatedAtUtc = task.CreatedAtUtc,
            AuthorId = task.SetByUserId,
            AuthorLastName = author == null ? null : author.FullName.LastName,
            AuthorFirstName = author == null ? null : author.FullName.FirstName,
            AuthorMiddleName = author == null ? null : author.FullName.MiddleName
        };

    /// <summary>The columns of a task that the read models are built from.</summary>
    private sealed class TaskRow
    {
        public Guid Id { get; init; }

        public string Title { get; init; } = null!;

        public string? Description { get; init; }

        public Guid AssigneeId { get; init; }

        public string AssigneeLastName { get; init; } = null!;

        public string AssigneeFirstName { get; init; } = null!;

        public string? AssigneeMiddleName { get; init; }

        public Guid? AssigneeBranchId { get; init; }

        public DateTime DueAtUtc { get; init; }

        public StaffTaskStatus Status { get; init; }

        public TaskPriority Priority { get; init; }

        public TaskRecurrence Recurrence { get; init; }

        public bool NeedsReview { get; init; }

        public IReadOnlyList<Guid> WatcherIds { get; init; } = [];

        public int CommentCount { get; init; }

        public int FileCount { get; init; }

        public EntityKind? SubjectKind { get; init; }

        public Guid? SubjectId { get; init; }

        public DateTime? CompletedAtUtc { get; init; }

        public DateTime CreatedAtUtc { get; init; }

        public Guid? AuthorId { get; init; }

        public string? AuthorLastName { get; init; }

        public string? AuthorFirstName { get; init; }

        public string? AuthorMiddleName { get; init; }
    }
}
