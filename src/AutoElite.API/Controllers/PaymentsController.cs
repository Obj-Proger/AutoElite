using AutoElite.API.Common;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Payments;
using AutoElite.Application.Payments.CancelPayment;
using AutoElite.Application.Payments.ConfirmPayment;
using AutoElite.Application.Payments.GetContractPayments;
using AutoElite.Application.Payments.GetMyPayments;
using AutoElite.Application.Payments.GetPayments;
using AutoElite.Application.Payments.Online.CheckOnlinePayment;
using AutoElite.Application.Payments.Online.HandlePaymentNotification;
using AutoElite.Application.Payments.Online.StartOnlinePayment;
using AutoElite.Application.Payments.Refunds;
using AutoElite.Application.Payments.Refunds.GetRefundEstimate;
using AutoElite.Application.Payments.Refunds.RefundContract;
using AutoElite.Application.Payments.Reminders.RemindContractPayment;
using AutoElite.Application.Payments.RefundPayment;
using AutoElite.Application.Payments.RegisterPayment;
using AutoElite.Application.Payments.SetPaymentReference;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The payments towards contracts: recorded, confirmed, refunded and cancelled by managers and administrators, read by
/// students for their own contracts. A payment counts towards the debt of its contract only while it is confirmed, and
/// payments are never deleted.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/payments")]
public sealed class PaymentsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Finds the payments of a period, the latest first, a page at a time, with the totals per currency.</summary>
    /// <param name="from">The first UTC day of the period.</param>
    /// <param name="to">The last UTC day of the period.</param>
    /// <param name="method">How the payments were made.</param>
    /// <param name="status">The status of the payments, for example confirmed ones for the income.</param>
    /// <param name="registeredByUserId">The staff member who recorded the payments.</param>
    /// <param name="branchId">The branch of the contracts.</param>
    /// <param name="search">Text in the contract number or the student's name.</param>
    /// <param name="page">The page, from 1.</param>
    /// <param name="pageSize">The number of payments on a page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The page of payments and the totals of all payments found.</returns>
    [HttpGet]
    [ProducesResponseType<PaymentReport>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayments(
        DateOnly? from,
        DateOnly? to,
        PaymentMethod? method,
        PaymentStatus? status,
        Guid? registeredByUserId,
        Guid? branchId,
        string? search,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(
            new GetPaymentsQuery(from, to, method, status, registeredByUserId, branchId, search, page, pageSize),
            cancellationToken));

    /// <summary>Lists the payments of the signed-in student across all of their contracts, the latest first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The payments.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/me/payments")]
    [ProducesResponseType<IReadOnlyList<PaymentItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyPayments(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyPaymentsQuery(), cancellationToken));

    /// <summary>Lists the payment history of a contract; a student reads only their own contracts.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The payments.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/payments")]
    [ProducesResponseType<IReadOnlyList<PaymentItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetContractPayments(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractPaymentsQuery(contractId), cancellationToken));

    /// <summary>
    /// Records a payment towards a contract in the currency of the contract; money already received can be confirmed at
    /// once. The Location header leads to the payments of the contract.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The amount, the method, the purpose, the reference and whether to confirm it now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the payment.</returns>
    [HttpPost("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/payments")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RegisterPayment(
        Guid contractId, RegisterPaymentCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { ContractId = contractId }, cancellationToken),
            nameof(GetContractPayments),
            new { contractId });

    /// <summary>
    /// Confirms that the money of a recorded payment has arrived: the amount counts towards the contract, and the student
    /// is notified.
    /// </summary>
    /// <param name="paymentId">The payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{paymentId:guid}/confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Confirm(Guid paymentId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ConfirmPaymentCommand(paymentId), cancellationToken));

    /// <summary>
    /// Returns what is left of a confirmed payment the way it came in; an online payment goes back through its payment
    /// service and may take a while.
    /// </summary>
    /// <param name="paymentId">The payment; it takes the place of the one in the body.</param>
    /// <param name="command">The reason of the refund.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What happened to the money.</returns>
    [HttpPost("{paymentId:guid}/refund")]
    [ProducesResponseType<RefundOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Refund(Guid paymentId, RefundPaymentCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PaymentId = paymentId }, cancellationToken));

    /// <summary>
    /// Cancels a recorded payment that was entered by mistake or never arrived, with the reason, which stays in the
    /// history.
    /// </summary>
    /// <param name="paymentId">The payment; it takes the place of the one in the body.</param>
    /// <param name="command">The reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{paymentId:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Cancel(Guid paymentId, CancelPaymentCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PaymentId = paymentId }, cancellationToken));

    /// <summary>Records the bank or gateway identifier of a recorded payment, for example from a bank statement.</summary>
    /// <param name="paymentId">The payment; it takes the place of the one in the body.</param>
    /// <param name="command">The identifier in the bank or gateway.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{paymentId:guid}/reference")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetReference(
        Guid paymentId, SetPaymentReferenceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PaymentId = paymentId }, cancellationToken));

    /// <summary>Lists the refunds of a contract; a student reads only their own contracts.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The refunds, oldest first.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/refunds")]
    [ProducesResponseType<IReadOnlyList<RefundItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetContractRefunds(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractRefundsQuery(contractId), cancellationToken));

    /// <summary>
    /// Estimates what to return to the customer of a contract: what was paid, what the training received is worth, and
    /// the payments the money can come back from.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The estimate.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/refund-estimate")]
    [ProducesResponseType<RefundEstimateDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetRefundEstimate(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetRefundEstimateQuery(contractId), cancellationToken));

    /// <summary>
    /// Returns part or all of the money paid under a contract over its payments, the latest first, and terminates the
    /// contract too if asked.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The amount, how it goes back, the reason and the termination.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What happened to the money.</returns>
    [HttpPost("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/refunds")]
    [ProducesResponseType<RefundOutcome>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RefundContract(Guid contractId, RefundContractCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Reminds the student of a contract to pay the next part of the schedule, or the debt.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/payment-reminders")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RemindPayment(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RemindContractPaymentCommand(contractId), cancellationToken));

    /// <summary>
    /// Starts an online payment of the signed-in student's contract; the student pays on the page of the payment
    /// service the answer leads to and comes back to the client's return page.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The amount; by default the next part of the schedule.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The payment and the address of the page to pay on.</returns>
    [HttpPost("/" + ApiRoutes.Prefix + "/contracts/{contractId:guid}/online-payments")]
    [ProducesResponseType<OnlinePaymentStarted>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> StartOnlinePayment(
        Guid contractId, StartOnlinePaymentCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Asks the payment service how an online payment went, records it and reports it.</summary>
    /// <param name="paymentId">The payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>How the payment stands.</returns>
    [HttpPost("{paymentId:guid}/check")]
    [ProducesResponseType<OnlinePaymentState>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> CheckOnlinePayment(Guid paymentId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new CheckOnlinePaymentCommand(paymentId), cancellationToken));

    /// <summary>
    /// Takes a notification of the payment service. The service is told to send it again when the answer is not
    /// successful; what the notification names is always read back from the service.
    /// </summary>
    /// <param name="provider">The payment service that sends it.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("notifications/{provider}")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [RequestSizeLimit(MaxNotificationBytes)]
    public async Task<IActionResult> Notify(PaymentProvider provider, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();

        return Respond(await dispatcher.Send(new HandlePaymentNotificationCommand(provider, body, signature), cancellationToken));
    }

    /// <summary>The largest notification taken, in bytes; the services send far less.</summary>
    private const int MaxNotificationBytes = 256 * 1024;
}
