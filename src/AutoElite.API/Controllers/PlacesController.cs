using AutoElite.API.Common;
using AutoElite.Application.Places;
using AutoElite.Application.Places.CreatePlace;
using AutoElite.Application.Places.DeactivatePlace;
using AutoElite.Application.Places.GetPlace;
using AutoElite.Application.Places.GetPlaces;
using AutoElite.Application.Places.ReactivatePlace;
using AutoElite.Application.Places.UpdatePlace;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>The places where driving lessons start: read by driving instructors, managed by administrators.</summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/places")]
public sealed class PlacesController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Lists the places.</summary>
    /// <param name="branchId">The branch of the places.</param>
    /// <param name="isActive">Whether the places are active; all when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The places.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PlaceItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPlaces(Guid? branchId, bool? isActive, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPlacesQuery(branchId, isActive), cancellationToken));

    /// <summary>Reads a place.</summary>
    /// <param name="placeId">The place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The place.</returns>
    [HttpGet("{placeId:guid}")]
    [ProducesResponseType<PlaceItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetPlace(Guid placeId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPlaceQuery(placeId), cancellationToken));

    /// <summary>Adds a place.</summary>
    /// <param name="command">The name, the address, a description and the branch of the place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the place.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CreatePlace(CreatePlaceCommand command, CancellationToken cancellationToken) =>
        RespondCreated(await dispatcher.Send(command, cancellationToken), nameof(GetPlace), "placeId");

    /// <summary>Changes a place.</summary>
    /// <param name="placeId">The place; it takes the place of the one in the body.</param>
    /// <param name="command">The name, the address, a description and the branch of the place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{placeId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdatePlace(
        Guid placeId, UpdatePlaceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PlaceId = placeId }, cancellationToken));

    /// <summary>Takes a place out of use.</summary>
    /// <param name="placeId">The place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{placeId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Deactivate(Guid placeId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeactivatePlaceCommand(placeId), cancellationToken));

    /// <summary>Puts a place back in use.</summary>
    /// <param name="placeId">The place.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{placeId:guid}/reactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reactivate(Guid placeId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ReactivatePlaceCommand(placeId), cancellationToken));
}
