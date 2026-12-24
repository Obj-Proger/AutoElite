using AutoElite.API.Common;
using AutoElite.Application.Analytics;
using AutoElite.Application.Pay;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The hours and the pay of the staff by months: administrators keep the rates and close the months; everyone sees their own as
/// far as the school shows it.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/pay")]
public sealed class PayController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the hours and the pay of the staff for a month.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="branchId">Only staff of this branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The month with the staff, sorted by name.</returns>
    [HttpGet]
    [ProducesResponseType<PayMonthDetails>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMonth(DateOnly month, Guid? branchId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPayMonthQuery(month, branchId), cancellationToken));

    /// <summary>Reads the hours of the caller for a month, and the pay if the school shows it to the staff.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The hours and the pay.</returns>
    [HttpGet("me")]
    [ProducesResponseType<MyPay>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    public async Task<IActionResult> GetMine(DateOnly month, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyPayQuery(month), cancellationToken));

    /// <summary>Reads the lessons and the adjustments behind the pay of a staff member for a month.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="userId">The staff member; the signed-in one when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The lessons, the earliest first, and the adjustments of an open month.</returns>
    [HttpGet("work")]
    [ProducesResponseType<PayWork>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    public async Task<IActionResult> GetWork(DateOnly month, Guid? userId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPayWorkQuery(month, userId), cancellationToken));

    /// <summary>Downloads the hours and the pay of a month as an Excel workbook or a PDF document.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="format">The file format.</param>
    /// <param name="branchId">Only staff of this branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The file.</returns>
    [HttpGet("export")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/pdf",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> Export(
        DateOnly month, ReportFormat format, Guid? branchId, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new ExportPayQuery(month, format, branchId), cancellationToken);
        if (result.IsFailure)
            return Failure(result.Error);

        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    /// <summary>Closes a month that is over, so that its pay does not change any more.</summary>
    /// <param name="command">The month, and whether to close it although some lessons are not marked.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CloseMonth(ClosePayMonthCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Reads the rates of a staff member with their history.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The rates, the latest first.</returns>
    [HttpGet("rates")]
    [ProducesResponseType<IReadOnlyList<PayRateItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRates(Guid userId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetPayRatesQuery(userId), cancellationToken));

    /// <summary>Sets what a staff member is paid from a day on.</summary>
    /// <param name="command">The staff member, the first day and the rates.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("rates")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetRate(SetPayRateCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Deletes a rate that starts in an open month.</summary>
    /// <param name="rateId">The rate.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("rates/{rateId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteRate(Guid rateId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeletePayRateCommand(rateId), cancellationToken));

    /// <summary>Adds an amount to the pay of a staff member for an open month, or deducts one.</summary>
    /// <param name="command">The staff member, the month, the amount and the reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the adjustment.</returns>
    [HttpPost("adjustments")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AddAdjustment(AddPayAdjustmentCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command, cancellationToken), nameof(GetWork), new { command.Month, command.UserId });

    /// <summary>Deletes an adjustment of an open month.</summary>
    /// <param name="adjustmentId">The adjustment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("adjustments/{adjustmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteAdjustment(Guid adjustmentId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeletePayAdjustmentCommand(adjustmentId), cancellationToken));
}
