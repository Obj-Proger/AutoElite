using AutoElite.API.Common;
using AutoElite.Application.Staff;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The staff of the school with their documents and absences: managed by administrators; a manager sees who is away, and
/// everyone sees their own card and asks for absences.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/staff")]
public sealed class StaffController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Lists the staff with what needs attention: who is away and whose documents end.</summary>
    /// <param name="search">A part of the name, the phone or the email.</param>
    /// <param name="role">Only holders of this role.</param>
    /// <param name="branchId">Only staff of this branch.</param>
    /// <param name="isActive">Whether they still work; all when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The staff, sorted by name.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StaffItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> GetStaff(
        string? search, UserRole? role, Guid? branchId, bool? isActive, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffQuery(search, role, branchId, isActive), cancellationToken));

    /// <summary>Reads the card of a member of the staff: documents and absences.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The card.</returns>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType<StaffCard>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetCard(Guid userId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffCardQuery(userId), cancellationToken));

    /// <summary>Reads the cars and the students of a driving instructor and, for an administrator, how the students rate them.</summary>
    /// <param name="userId">The instructor; an instructor reads only their own.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The cars, the number of students and the ratings.</returns>
    [HttpGet("{userId:guid}/driving")]
    [ProducesResponseType<InstructorWork>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInstructorWork(Guid userId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetInstructorWorkQuery(userId), cancellationToken));

    /// <summary>Reads the card of the signed-in member of the staff.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The card.</returns>
    [HttpGet("me")]
    [ProducesResponseType<StaffCard>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCard(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStaffCardQuery(), cancellationToken));

    /// <summary>Adds a document to a member of the staff; it takes the place of an earlier one of the same kind.</summary>
    /// <param name="userId">The staff member; it takes the place of the one in the body.</param>
    /// <param name="command">The kind, the number and the term.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the document.</returns>
    [HttpPost("{userId:guid}/papers")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> AddPaper(Guid userId, AddStaffPaperCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { UserId = userId }, cancellationToken), nameof(GetCard), new { userId });

    /// <summary>Changes a document of a member of the staff.</summary>
    /// <param name="paperId">The document; it takes the place of the one in the body.</param>
    /// <param name="command">The number and the term.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("papers/{paperId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdatePaper(
        Guid paperId, UpdateStaffPaperCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PaperId = paperId }, cancellationToken));

    /// <summary>Deletes a document of a member of the staff with its files.</summary>
    /// <param name="paperId">The document.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("papers/{paperId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> DeletePaper(Guid paperId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteStaffPaperCommand(paperId), cancellationToken));

    /// <summary>Lists absences: of everyone for administrators, of the branches for managers, own ones for instructors.</summary>
    /// <param name="from">Only absences that end on this day or later.</param>
    /// <param name="until">Only absences that start on this day or earlier.</param>
    /// <param name="userId">Only absences of this staff member.</param>
    /// <param name="onlyRequested">Whether only those that wait for a decision are listed.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The absences, the earliest first.</returns>
    [HttpGet("absences")]
    [ProducesResponseType<IReadOnlyList<AbsenceItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAbsences(
        DateOnly? from, DateOnly? until, Guid? userId, bool onlyRequested, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetAbsencesQuery(from, until, userId, onlyRequested), cancellationToken));

    /// <summary>Counts the windows, lessons and tasks an absence on these days touches.</summary>
    /// <param name="from">The first day away.</param>
    /// <param name="until">The last day away.</param>
    /// <param name="userId">The staff member; the signed-in one when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The numbers.</returns>
    [HttpGet("absences/preview")]
    [ProducesResponseType<AbsencePreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> PreviewAbsence(
        DateOnly from, DateOnly until, Guid? userId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new PreviewAbsenceQuery(from, until, userId), cancellationToken));

    /// <summary>Enters an absence; one asked for by a member of the staff may wait for an administrator.</summary>
    /// <param name="command">The days, the reason and the stand-in.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What became of the absence and of the windows.</returns>
    [HttpPost("absences")]
    [ProducesResponseType<AbsenceOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> EnterAbsence(EnterAbsenceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Changes the days, the comment and the stand-in of an absence.</summary>
    /// <param name="absenceId">The absence; it takes the place of the one in the body.</param>
    /// <param name="command">The new days, comment and stand-in.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What became of the absence and of the windows.</returns>
    [HttpPut("absences/{absenceId:guid}")]
    [ProducesResponseType<AbsenceOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ChangeAbsence(
        Guid absenceId, ChangeAbsenceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { AbsenceId = absenceId }, cancellationToken));

    /// <summary>Approves or declines an absence that waits for a decision.</summary>
    /// <param name="absenceId">The absence; it takes the place of the one in the body.</param>
    /// <param name="command">The decision.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What became of the absence and of the windows.</returns>
    [HttpPost("absences/{absenceId:guid}/decision")]
    [ProducesResponseType<AbsenceOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DecideAbsence(
        Guid absenceId, DecideAbsenceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { AbsenceId = absenceId }, cancellationToken));

    /// <summary>Calls an absence off; one that has begun ends the day before.</summary>
    /// <param name="absenceId">The absence.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What became of the absence and of the windows.</returns>
    [HttpDelete("absences/{absenceId:guid}")]
    [ProducesResponseType<AbsenceOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CancelAbsence(Guid absenceId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new CancelAbsenceCommand(absenceId), cancellationToken));
}
