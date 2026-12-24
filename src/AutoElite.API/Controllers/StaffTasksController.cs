using AutoElite.API.Common;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.StaffTasks.CompleteStaffTask;
using AutoElite.Application.StaffTasks.CreateStaffTask;
using AutoElite.Application.StaffTasks.GetMyStaffTasks;
using AutoElite.Application.StaffTasks.GetStaffTask;
using AutoElite.Application.StaffTasks.GetStaffTaskCounts;
using AutoElite.Application.StaffTasks.GetStaffTasks;
using AutoElite.Application.StaffTasks.ReassignStaffTask;
using AutoElite.Application.StaffTasks.ReopenStaffTask;
using AutoElite.Application.StaffTasks.StartStaffTask;
using AutoElite.Application.StaffTasks.UpdateStaffTask;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The tasks of the staff: given, changed and reassigned by managers and administrators, worked on by their assignees.
/// A manager manages the tasks of the staff of their own branch, and an instructor sets tasks for themselves. The files of a
/// task are its documents.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/staff-tasks")]
public sealed class StaffTasksController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>
    /// Finds the tasks the signed-in staff member may see, the nearest deadline first: those they do, set or follow, and for a
    /// manager or an administrator those of the staff they manage.
    /// </summary>
    /// <param name="assigneeId">The staff member responsible.</param>
    /// <param name="status">The status of the tasks.</param>
    /// <param name="overdueOnly">Only open tasks past their deadline.</param>
    /// <param name="subjectKind">The kind of the record the tasks are about, for example a lead.</param>
    /// <param name="subjectId">The record; given together with the kind.</param>
    /// <param name="view">Which of these tasks to show.</param>
    /// <param name="openOnly">Only tasks that are not done.</param>
    /// <param name="page">The page, from 1.</param>
    /// <param name="pageSize">The number of tasks on a page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The page of tasks.</returns>
    [HttpGet]
    [ProducesResponseType<PagedList<StaffTaskListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTasks(
        Guid? assigneeId,
        StaffTaskStatus? status,
        bool overdueOnly = false,
        EntityKind? subjectKind = null,
        Guid? subjectId = null,
        StaffTaskView view = StaffTaskView.All,
        bool openOnly = false,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(
            new GetStaffTasksQuery(assigneeId, status, overdueOnly, subjectKind, subjectId, view, openOnly, page, pageSize),
            cancellationToken));

    /// <summary>Counts the open tasks of each view of the list.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The counts.</returns>
    [HttpGet("counts")]
    [ProducesResponseType<StaffTaskCounts>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCounts(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffTaskCountsQuery(), cancellationToken));

    /// <summary>Reads the tasks of the signed-in staff member, the nearest deadline first.</summary>
    /// <param name="status">The status of the tasks.</param>
    /// <param name="overdueOnly">Only open tasks past their deadline.</param>
    /// <param name="page">The page, from 1.</param>
    /// <param name="pageSize">The number of tasks on a page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The page of tasks.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/me/staff-tasks")]
    [ProducesResponseType<PagedList<StaffTaskListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyTasks(
        StaffTaskStatus? status,
        bool overdueOnly = false,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(new GetMyStaffTasksQuery(status, overdueOnly, page, pageSize), cancellationToken));

    /// <summary>Reads a task: for its people, or for a manager or administrator who manages it.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The task.</returns>
    [HttpGet("{taskId:guid}")]
    [ProducesResponseType<StaffTaskDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetTask(Guid taskId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffTaskQuery(taskId), cancellationToken));

    /// <summary>
    /// Gives a staff member a task with a deadline in the future, optionally about a record and repeating; the assignee
    /// is notified.
    /// </summary>
    /// <param name="command">What the task says, the assignee and the watchers.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the task.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> CreateTask(CreateStaffTaskCommand command, CancellationToken cancellationToken) =>
        RespondCreated(await dispatcher.Send(command, cancellationToken), nameof(GetTask), "taskId");

    /// <summary>
    /// Changes what an open task says and who follows it; everything left out of the body is cleared. A new deadline allows a
    /// new overdue reminder.
    /// </summary>
    /// <param name="taskId">The task; it takes the place of the one in the body.</param>
    /// <param name="command">What the task says now and its watchers.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{taskId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateTask(Guid taskId, UpdateStaffTaskCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { TaskId = taskId }, cancellationToken));

    /// <summary>Gives an open task to another staff member, who is notified.</summary>
    /// <param name="taskId">The task; it takes the place of the one in the body.</param>
    /// <param name="command">The new assignee.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{taskId:guid}/assignee")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reassign(Guid taskId, ReassignStaffTaskCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { TaskId = taskId }, cancellationToken));

    /// <summary>Starts work on a new task.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{taskId:guid}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Start(Guid taskId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new StartStaffTaskCommand(taskId), cancellationToken));

    /// <summary>
    /// Completes an open task; a repeating task gets its next occurrence. A task that needs a review is sent to it instead,
    /// unless the caller may check it.
    /// </summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{taskId:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Complete(Guid taskId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new CompleteStaffTaskCommand(taskId), cancellationToken));

    /// <summary>Returns a task on review to its assignee, who is notified; the reason stays as a comment.</summary>
    /// <param name="taskId">The task; it takes the place of the one in the body.</param>
    /// <param name="command">What to redo, if said.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{taskId:guid}/return")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Return(Guid taskId, ReturnStaffTaskCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { TaskId = taskId }, cancellationToken));

    /// <summary>Writes a comment on a task; the other people of the task are notified.</summary>
    /// <param name="taskId">The task; it takes the place of the one in the body.</param>
    /// <param name="command">The text.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the comment.</returns>
    [HttpPost("{taskId:guid}/comments")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Comment(Guid taskId, AddStaffTaskCommentCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { TaskId = taskId }, cancellationToken), nameof(GetTask), new { taskId });

    /// <summary>Returns a done task to work; the next occurrence of a repeating task, already created, stays.</summary>
    /// <param name="taskId">The task.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{taskId:guid}/reopen")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reopen(Guid taskId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ReopenStaffTaskCommand(taskId), cancellationToken));
}
