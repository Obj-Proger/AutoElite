using AutoElite.API.Common;
using AutoElite.Application.StudentPaths.StateExam;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The attempts at the state exam in the traffic police. Staff change and confirm them; a student changes or takes
/// back their own report until it is confirmed. An attempt is recorded on its contract.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/state-exam-attempts")]
public sealed class StateExamAttemptsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Changes an attempt; a change by staff also confirms a student's report.</summary>
    /// <param name="attemptId">The attempt; it takes the place of the one in the body.</param>
    /// <param name="command">The part, the outcome, the date and the details.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{attemptId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Update(
        Guid attemptId, UpdateStateExamAttemptCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { AttemptId = attemptId }, cancellationToken));

    /// <summary>Confirms an attempt the student reported.</summary>
    /// <param name="attemptId">The attempt.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{attemptId:guid}/confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Confirm(Guid attemptId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ConfirmStateExamAttemptCommand(attemptId), cancellationToken));

    /// <summary>Deletes an attempt recorded by mistake.</summary>
    /// <param name="attemptId">The attempt.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{attemptId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid attemptId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteStateExamAttemptCommand(attemptId), cancellationToken));
}
