using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The tasks of the staff: those given to the user, those they gave and those they watch, read from the API or, without a
/// network, from the device. A task is marked done through the queue of actions; the other changes need the network.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class StaffTasks(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    // The tasks read at once: enough for the open tasks of one person, and the last of those done.
    private const int OpenSize = 100;
    private const int DoneSize = 50;

    /// <summary>Reads the open tasks of the user, the earliest due first.</summary>
    /// <param name="view">Which of them: given to the user, given by them or watched.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The tasks.</returns>
    public Task<Cached<IReadOnlyList<StaffTaskListItem>>> ReadOpenAsync(StaffTaskView view, CancellationToken cancellationToken) =>
        ReadAsync(view, null, OpenSize, cancellationToken);

    /// <summary>Reads the tasks the user has done, the last done first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The tasks.</returns>
    public Task<Cached<IReadOnlyList<StaffTaskListItem>>> ReadDoneAsync(CancellationToken cancellationToken) =>
        ReadAsync(StaffTaskView.Mine, StaffTaskStatus.Done, DoneSize, cancellationToken);

    /// <summary>Counts the open tasks of the user in each view and those overdue.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The numbers.</returns>
    public Task<Cached<StaffTaskCounts>> ReadCountsAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "staff-tasks/counts",
            token => createApi().Api.V1.StaffTasks.Counts.GetAsync(cancellationToken: token),
            StaffTaskCounts.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads a task with its description and comments.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The task.</returns>
    public Task<Cached<StaffTaskDetails>> ReadAsync(Guid taskId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"staff-tasks/{taskId:N}"),
            token => createApi().Api.V1.StaffTasks[taskId].GetAsync(cancellationToken: token),
            StaffTaskDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the staff the office can give tasks to.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The people who work at the school, in the part of it the user manages.</returns>
    public Task<Cached<IReadOnlyList<StaffItem>>> ReadStaffAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "staff/active",
            token => createApi().Api.V1.Staff.GetAsync(request => request.QueryParameters.IsActive = true, token),
            StaffItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Gives a new task.</summary>
    /// <param name="task">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the task is given.</returns>
    public Task CreateAsync(CreateStaffTaskCommand task, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks.PostAsync(task, cancellationToken: cancellationToken);

    /// <summary>Starts a new task.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the task is started.</returns>
    public Task StartAsync(Guid taskId, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks[taskId].Start.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Sends a task that waits for its check back to work.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="reason">What is still to be done, if said.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the task is back in work.</returns>
    public Task ReturnAsync(Guid taskId, string? reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks[taskId].Return.PostAsync(
            new ReturnStaffTaskCommand { TaskId = taskId, Reason = reason }, cancellationToken: cancellationToken);

    /// <summary>Opens a task that was done again.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the task is open.</returns>
    public Task ReopenAsync(Guid taskId, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks[taskId].Reopen.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Writes a comment on a task.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="text">The comment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the comment is written.</returns>
    public Task CommentAsync(Guid taskId, string text, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks[taskId].Comments.PostAsync(
            new AddStaffTaskCommentCommand { TaskId = taskId, Text = text }, cancellationToken: cancellationToken);

    /// <summary>Hands a task over to another member of the staff.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="assigneeId">Who is to do it now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the task is handed over.</returns>
    public Task HandOverAsync(Guid taskId, Guid assigneeId, CancellationToken cancellationToken) =>
        createApi().Api.V1.StaffTasks[taskId].Assignee.PutAsync(
            new ReassignStaffTaskCommand { TaskId = taskId, AssigneeId = assigneeId }, cancellationToken: cancellationToken);

    private Task<Cached<IReadOnlyList<StaffTaskListItem>>> ReadAsync(
        StaffTaskView view, StaffTaskStatus? status, int size, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            $"staff-tasks/{view}/{status?.ToString() ?? "open"}",
            async token => (await createApi().Api.V1.StaffTasks.GetAsync(
                request =>
                {
                    request.QueryParameters.View = view;
                    request.QueryParameters.Status = status;
                    request.QueryParameters.OpenOnly = status is null;
                    request.QueryParameters.PageSize = size;
                },
                token))?.Items,
            StaffTaskListItem.CreateFromDiscriminatorValue,
            cancellationToken);
}
