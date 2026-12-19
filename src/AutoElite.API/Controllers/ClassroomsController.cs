using AutoElite.API.Common;
using AutoElite.Application.Theory;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The classrooms of the branches where theory lessons are held, kept by administrators; two lessons may not share a
/// classroom at the same time.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/classrooms")]
public sealed class ClassroomsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the classrooms, inactive ones included, by branch and name.</summary>
    /// <param name="branchId">Only the classrooms of this branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The classrooms.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ClassroomItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClassrooms(Guid? branchId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetClassroomsQuery(branchId), cancellationToken));

    /// <summary>Adds a classroom to a branch; its name is unique within the branch.</summary>
    /// <param name="command">The branch, the name and the number of seats.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the classroom.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Create(CreateClassroomCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command, cancellationToken), nameof(GetClassrooms), new { branchId = command.BranchId });

    /// <summary>Renames a classroom or changes its number of seats.</summary>
    /// <param name="classroomId">The classroom; it takes the place of the one in the body.</param>
    /// <param name="command">The name and the number of seats.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{classroomId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Update(Guid classroomId, UpdateClassroomCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ClassroomId = classroomId }, cancellationToken));

    /// <summary>Takes a classroom out of use, or back; lessons already in it keep it.</summary>
    /// <param name="classroomId">The classroom; it takes the place of the one in the body.</param>
    /// <param name="command">Whether the classroom is in use.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{classroomId:guid}/active")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> SetActive(Guid classroomId, SetClassroomActiveCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ClassroomId = classroomId }, cancellationToken));
}
