using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.StaffTasks;

/// <summary>Reads staff tasks for queries.</summary>
public interface IStaffTaskQueries
{
    /// <summary>
    /// Reads one page of the tasks that match the filter and that the reader may see, the nearest deadline first.
    /// </summary>
    /// <param name="filter">The conditions of the list.</param>
    /// <param name="reader">Who reads.</param>
    /// <param name="page">The page to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PagedList<StaffTaskListItem>> GetListAsync(
        StaffTaskListFilter filter, StaffTaskReader reader, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Counts the open tasks of each view of the list.</summary>
    /// <param name="reader">Who reads.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<StaffTaskCounts> GetCountsAsync(StaffTaskReader reader, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Reads the card of a task, without the rights of the caller.</summary>
    /// <param name="taskId">The identifier of the task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card, or <see langword="null"/> if the task does not exist.</returns>
    Task<StaffTaskDetails?> GetDetailsAsync(Guid taskId, CancellationToken cancellationToken = default);
}
