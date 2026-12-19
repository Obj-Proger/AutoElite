using AutoElite.API.Common;
using AutoElite.Application.Theory;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The theory of the signed-in student on one of their contracts: the programme, the materials of open topics, the
/// self-study checks and the lessons of other groups to make up a missed topic.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/me/theory")]
public sealed class MyTheoryController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the student's programme: each topic with its state, the lessons, the debt and the ways to make it up.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The theory of the student.</returns>
    [HttpGet("{contractId:guid}")]
    [ProducesResponseType<StudentTheoryDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetTheory(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyTheoryQuery(contractId), cancellationToken));

    /// <summary>
    /// Reads a topic: its state, its materials once open to the student, the latest self-study check and the lessons of
    /// other groups that cover it.
    /// </summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The topic.</returns>
    [HttpGet("{contractId:guid}/topics/{topicId:guid}")]
    [ProducesResponseType<StudentTopicDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetTopic(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyTheoryTopicQuery(contractId, topicId), cancellationToken));

    /// <summary>Starts a self-study check of a missed topic: questions drawn from the topics of the bank it is linked to.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The check with its questions.</returns>
    [HttpPost("{contractId:guid}/topics/{topicId:guid}/check")]
    [ProducesResponseType<TopicCheckDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> StartCheck(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new StartTopicCheckCommand(contractId, topicId), cancellationToken));

    /// <summary>Submits the answers of a check; a check passed by the school's threshold counts the topic.</summary>
    /// <param name="checkId">The check; it takes the place of the one in the body.</param>
    /// <param name="command">The answers.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The result.</returns>
    [HttpPost("checks/{checkId:guid}")]
    [ProducesResponseType<TopicCheckResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SubmitCheck(Guid checkId, SubmitTopicCheckCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { CheckId = checkId }, cancellationToken));

    /// <summary>Counts a missed topic studied on one's own, when the topic has no questions to check it with.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/topics/{topicId:guid}/studied")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> MarkStudied(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new MarkTopicStudiedCommand(contractId, topicId), cancellationToken));

    /// <summary>Signs up for a lesson of another group of the course as a guest, to make up its topics.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/guest-lessons/{lessonId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> JoinAsGuest(Guid contractId, Guid lessonId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new JoinLessonAsGuestCommand(contractId, lessonId), cancellationToken));

    /// <summary>Gives up a lesson the student signed up for as a guest, before it starts.</summary>
    /// <param name="contractId">The student's contract.</param>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{contractId:guid}/guest-lessons/{lessonId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> LeaveGuestLesson(Guid contractId, Guid lessonId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new LeaveGuestLessonCommand(contractId, lessonId), cancellationToken));
}
