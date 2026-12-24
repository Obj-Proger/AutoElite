namespace AutoElite.Application.StaffTasks.GetStaffTaskCounts;

/// <summary>Counts the caller's open tasks for the views of the task list and the badge of the menu.</summary>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.DrivingInstructor, UserRole.TheoryInstructor)]
public sealed record GetStaffTaskCountsQuery : IQuery<StaffTaskCounts>;
