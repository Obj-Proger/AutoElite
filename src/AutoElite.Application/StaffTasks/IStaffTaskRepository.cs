namespace AutoElite.Application.StaffTasks;

/// <summary>Loads and adds staff tasks for commands.</summary>
public interface IStaffTaskRepository : IRepository<StaffTask>
{
    /// <summary>
    /// Loads tasks to work on past their deadline whose assignee has not been reminded for the current deadline, the
    /// earliest deadline first; those on review wait for someone else.
    /// </summary>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="limit">The most tasks to load; the rest wait for the next run.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffTask>> GetOverdueToRemindAsync(DateTime utcNow, int limit, CancellationToken cancellationToken = default);

    /// <summary>Loads the open tasks the system set because of the deadlines of records of a kind.</summary>
    /// <param name="subjectKind">The kind of the records the tasks are about.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffTask>> GetOpenOfSystemAsync(EntityKind subjectKind, CancellationToken cancellationToken = default);
}
