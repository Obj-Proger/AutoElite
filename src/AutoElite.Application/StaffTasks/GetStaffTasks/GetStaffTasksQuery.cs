using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.StaffTasks.GetStaffTasks;

/// <summary>
/// Reads a page of the tasks the caller may see, the nearest deadline first: every task for an administrator, the tasks of
/// the staff of the manager's branch for a manager, and for everyone the tasks they do, set or follow.
/// </summary>
/// <param name="AssigneeId">Only tasks of this staff member.</param>
/// <param name="Status">Only tasks in this status.</param>
/// <param name="OverdueOnly">Only open tasks past their deadline.</param>
/// <param name="SubjectKind">Only tasks about a record of this kind, for example the tasks on a lead's card.</param>
/// <param name="SubjectId">The identifier of that record; given together with the kind.</param>
/// <param name="View">Which of these tasks to show.</param>
/// <param name="OpenOnly">Only tasks that are not done.</param>
/// <param name="Page">The page number, starting from 1.</param>
/// <param name="PageSize">The number of tasks per page.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor)]
public sealed record GetStaffTasksQuery(
    Guid? AssigneeId = null,
    StaffTaskStatus? Status = null,
    bool OverdueOnly = false,
    EntityKind? SubjectKind = null,
    Guid? SubjectId = null,
    StaffTaskView View = StaffTaskView.All,
    bool OpenOnly = false,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IQuery<PagedList<StaffTaskListItem>>, IPagedQuery;
