using AutoElite.API.Common;
using AutoElite.Application.Theory;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The materials of the topics of a course, changed by administrators and theory instructors; they are added to a topic
/// through its course.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/topic-materials")]
public sealed class TopicMaterialsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Changes what a material holds; its kind stays.</summary>
    /// <param name="materialId">The material.</param>
    /// <param name="material">What it holds.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{materialId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Update(Guid materialId, TopicMaterialInput material, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdateTopicMaterialCommand(materialId, material), cancellationToken));

    /// <summary>Moves a material to another position among the materials of its topic.</summary>
    /// <param name="materialId">The material; it takes the place of the one in the body.</param>
    /// <param name="command">The new position, from 1.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{materialId:guid}/position")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Move(Guid materialId, MoveTopicMaterialCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { MaterialId = materialId }, cancellationToken));

    /// <summary>Removes a material; its file stays attached to the topic.</summary>
    /// <param name="materialId">The material.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{materialId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Remove(Guid materialId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RemoveTopicMaterialCommand(materialId), cancellationToken));
}
