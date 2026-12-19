using AutoElite.API.Common;
using AutoElite.Application.Theory;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>The school's own days off, which a schedule of theory lessons skips; kept by administrators.</summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/non-working-days")]
public sealed class NonWorkingDaysController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the days off that overlap a period, the earliest first.</summary>
    /// <param name="from">The first day of the period.</param>
    /// <param name="to">The last day of the period.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The days off.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<NonWorkingDayItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDays(DateOnly? from, DateOnly? to, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetNonWorkingDaysQuery(from, to), cancellationToken));

    /// <summary>Adds a day off, or several days in a row.</summary>
    /// <param name="command">The first and last day and a name.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the days off.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Create(CreateNonWorkingDayCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(await dispatcher.Send(command, cancellationToken), nameof(GetDays), new { });

    /// <summary>Changes days off.</summary>
    /// <param name="dayId">The days off; they take the place of the ones in the body.</param>
    /// <param name="command">The first and last day and a name.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{dayId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Update(Guid dayId, UpdateNonWorkingDayCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { DayId = dayId }, cancellationToken));

    /// <summary>Deletes days off; lessons already scheduled stay as they are.</summary>
    /// <param name="dayId">The days off.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{dayId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid dayId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteNonWorkingDayCommand(dayId), cancellationToken));
}
