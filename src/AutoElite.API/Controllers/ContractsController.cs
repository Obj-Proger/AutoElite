using AutoElite.API.Common;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Contracts;
using AutoElite.Application.Contracts.AssignContractCurator;
using AutoElite.Application.Contracts.ChangeContractPrice;
using AutoElite.Application.Contracts.ChangeContractTransmission;
using AutoElite.Application.Contracts.CompleteContract;
using AutoElite.Application.Contracts.ContractMoney;
using AutoElite.Application.Contracts.DrawUpContract;
using AutoElite.Application.Contracts.GetContract;
using AutoElite.Application.Contracts.GetContractMoney;
using AutoElite.Application.Contracts.GetContractStageCounts;
using AutoElite.Application.Contracts.GetContracts;
using AutoElite.Application.Contracts.GetMyContracts;
using AutoElite.Application.Contracts.GetMyCurator;
using AutoElite.Application.Contracts.QuoteContract;
using AutoElite.Application.Contracts.RescheduleContract;
using AutoElite.Application.Contracts.TerminateContract;
using AutoElite.Application.StudentPaths;
using AutoElite.Application.StudentPaths.Admission;
using AutoElite.Application.StudentPaths.Certificate;
using AutoElite.Application.StudentPaths.GetStudentPath;
using AutoElite.Application.StudentPaths.StateExam;
using AutoElite.Application.Theory;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The training contracts: drawn up and changed by managers and administrators, read by their students. A manager
/// works with the contracts of their own branch.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/contracts")]
public sealed class ContractsController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Finds contracts, a page at a time.</summary>
    /// <param name="search">Text in the number, the student's name or email address.</param>
    /// <param name="status">The status of the contracts.</param>
    /// <param name="courseId">The course.</param>
    /// <param name="branchId">The branch.</param>
    /// <param name="studentId">The student.</param>
    /// <param name="hasDebt">Whether the student owes money on the contracts.</param>
    /// <param name="curatorId">Only contracts this manager curates: the list «My students».</param>
    /// <param name="stage">The stage of the student's way.</param>
    /// <param name="medicalCertificateEnding">
    /// Only contracts of students whose medical certificate has ended or ends soon.
    /// </param>
    /// <param name="page">The page, from 1.</param>
    /// <param name="pageSize">The number of contracts on a page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The page of contracts.</returns>
    [HttpGet]
    [ProducesResponseType<PagedList<ContractListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContracts(
        string? search,
        ContractStatus? status,
        Guid? courseId,
        Guid? branchId,
        Guid? studentId,
        bool? hasDebt,
        Guid? curatorId,
        StudentStage? stage,
        bool medicalCertificateEnding = false,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(
            new GetContractsQuery(
                search, status, courseId, branchId, studentId, hasDebt, page, pageSize, curatorId, stage,
                medicalCertificateEnding),
            cancellationToken));

    /// <summary>
    /// Counts the contracts found by the same filter as the list, by the stage of the student's way, and those of
    /// students whose medical certificate has ended or ends soon: the chips over the list of students.
    /// </summary>
    /// <param name="search">Text in the number, the student's name or email address.</param>
    /// <param name="status">The status of the contracts.</param>
    /// <param name="courseId">The course.</param>
    /// <param name="branchId">The branch.</param>
    /// <param name="hasDebt">Whether the student owes money on the contracts.</param>
    /// <param name="curatorId">Only contracts this manager curates.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The counts.</returns>
    [HttpGet("stage-counts")]
    [ProducesResponseType<ContractStageCounts>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStageCounts(
        string? search,
        ContractStatus? status,
        Guid? courseId,
        Guid? branchId,
        bool? hasDebt,
        Guid? curatorId,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(
            new GetContractStageCountsQuery(search, status, courseId, branchId, hasDebt, curatorId), cancellationToken));

    /// <summary>
    /// Reads «Your manager» for the signed-in student: the curator to write to and call, and the phone of the school.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The curator, if any, and the phone of the school.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/me/curator")]
    [ProducesResponseType<MyCurator>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCurator(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyCuratorQuery(), cancellationToken));

    /// <summary>Lists the contracts of the signed-in student.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The contracts.</returns>
    [HttpGet("/" + ApiRoutes.Prefix + "/me/contracts")]
    [ProducesResponseType<IReadOnlyList<ContractListItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyContracts(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyContractsQuery(), cancellationToken));

    /// <summary>Reads a contract; a student reads only their own.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The contract.</returns>
    [HttpGet("{contractId:guid}")]
    [ProducesResponseType<ContractDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetContract(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractQuery(contractId), cancellationToken));

    /// <summary>
    /// Draws up a contract for a registered student; a price that is not given is the price of the course, and a number
    /// that is not given is made by the school's sequence.
    /// </summary>
    /// <param name="command">The student, the course and the terms.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the contract.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DrawUpContract(DrawUpContractCommand command, CancellationToken cancellationToken) =>
        RespondCreated(await dispatcher.Send(command, cancellationToken), nameof(GetContract), "contractId");

    /// <summary>
    /// Hands the student of a contract over to another manager, who takes over the office chat with its history.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/curator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AssignCurator(
        Guid contractId, AssignContractCuratorCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Changes the price of a contract.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The new price, in the currency of the contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/price")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ChangePrice(
        Guid contractId, ChangeContractPriceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Changes the transmission the student learns to drive.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The transmission.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/transmission")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ChangeTransmission(
        Guid contractId, ChangeContractTransmissionCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Changes the dates of a contract.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The start and the end date.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/dates")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reschedule(Guid contractId, RescheduleContractCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Completes a contract: the student has finished the training. Bookings of lessons that have not started are
    /// cancelled and the student leaves their study groups.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The date of completion.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/complete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Complete(Guid contractId, CompleteContractCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Terminates a contract early, with the reason. As when a contract is completed, the student's bookings of lessons
    /// that have not started are cancelled and the student leaves their study groups.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The reason and the date of termination.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/terminate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Terminate(Guid contractId, TerminateContractCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Works out the price and the payment schedule of a contract before it is drawn up, for the contract form: the
    /// course price, the discount, the services and the parts of the schedule.
    /// </summary>
    /// <param name="query">The course, the dates, the discount, the services and the schedule.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The price with its parts and the schedule.</returns>
    [HttpPost("quote")]
    [ProducesResponseType<ContractQuote>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Quote(QuoteContractQuery query, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(query, cancellationToken));

    /// <summary>
    /// Reads the money of a contract: how its price is made up, the payment schedule with what is paid of each part,
    /// the parties, and whether the student can pay online; a student reads only their own contracts.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The money of the contract.</returns>
    [HttpGet("{contractId:guid}/money")]
    [ProducesResponseType<ContractMoneyDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetMoney(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractMoneyQuery(contractId), cancellationToken));

    /// <summary>Gives a discount of the catalog to a contract, or takes it off; the price and the schedule follow.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The discount, or none to take it off.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/discount")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ApplyDiscount(
        Guid contractId, ApplyContractDiscountCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Adds an additional service of the catalog to a contract; the price and the schedule follow.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The service and how many units.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the new line.</returns>
    [HttpPost("{contractId:guid}/services")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AddService(Guid contractId, AddContractServiceCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { ContractId = contractId }, cancellationToken), nameof(GetMoney), new { contractId });

    /// <summary>Removes an additional service that was not provided from a contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="lineId">The line of the service.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{contractId:guid}/services/{lineId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RemoveService(Guid contractId, Guid lineId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RemoveContractServiceCommand(contractId, lineId), cancellationToken));

    /// <summary>Marks an additional service of a contract as provided, or not; the refund estimate counts it.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="lineId">The line; it takes the place of the one in the body.</param>
    /// <param name="command">Whether the service is provided.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/services/{lineId:guid}/provided")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> SetServiceProvided(
        Guid contractId, Guid lineId, SetContractServiceProvidedCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId, LineId = lineId }, cancellationToken));

    /// <summary>
    /// Sets the payment schedule of a contract from a template, or from parts given by hand that add up to the price.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The template or the parts.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/schedule")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetSchedule(Guid contractId, SetContractScheduleCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Changes who orders and pays under a contract and who represents a minor student, with the student's date of
    /// birth when it is not known yet.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The parties and the date of birth.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/parties")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ChangeParties(
        Guid contractId, ChangeContractPartiesCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Reads the student's way on a contract: the stage, the admission to the exams with its checks, the internal and
    /// the state exam, the medical certificate and the certificate of training. A student reads only their own.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The way.</returns>
    [HttpGet("{contractId:guid}/path")]
    [ProducesResponseType<StudentPathDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetPath(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetStudentPathQuery(contractId), cancellationToken));

    /// <summary>Admits the student to the exams by hand, though not every condition is met, with the reason.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/admission")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AdmitManually(
        Guid contractId, AdmitStudentManuallyCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Takes back the admission by hand: the student is admitted again only when the conditions are met.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{contractId:guid}/admission")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RevokeManualAdmission(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RevokeManualAdmissionCommand(contractId), cancellationToken));

    /// <summary>
    /// Issues the certificate of training once the internal exam is passed; by the rules of the school this may
    /// complete the contract.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The number and the date of issue.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{contractId:guid}/certificate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> IssueCertificate(
        Guid contractId, IssueCertificateCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Corrects the number or the date of the issued certificate of training.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The number and the date of issue.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{contractId:guid}/certificate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CorrectCertificate(
        Guid contractId, CorrectCertificateCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Records an attempt at the state exam in the traffic police: by staff, confirmed at once, or reported by the
    /// student, for the curator to confirm.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The part, the outcome, the date and the details.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the attempt.</returns>
    [HttpPost("{contractId:guid}/state-exam-attempts")]
    [ProducesResponseType<Guid>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RecordStateExamAttempt(
        Guid contractId, RecordStateExamAttemptCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Reads the theory of a contract: each topic with its state, the lessons of the student's groups and those they come
    /// to as a guest, the topics counted another way and the ways to make up a missed topic.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The theory of the student.</returns>
    [HttpGet("{contractId:guid}/theory")]
    [ProducesResponseType<StudentTheoryDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetTheory(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractTheoryQuery(contractId), cancellationToken));

    /// <summary>Counts a missed topic made up individually with the instructor, on the day it was made up.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The topic, the day and a comment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the credit.</returns>
    [HttpPost("{contractId:guid}/topic-credits")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> CreditTopic(Guid contractId, CreditTopicCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { ContractId = contractId }, cancellationToken), nameof(GetTheory), new { contractId });

    /// <summary>Takes back a topic counted another way; it becomes a debt again if it was missed.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="creditId">The credit.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{contractId:guid}/topic-credits/{creditId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> RevokeTopicCredit(Guid contractId, Guid creditId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new RevokeTopicCreditCommand(contractId, creditId), cancellationToken));

    /// <summary>
    /// Shows what a transfer to another group of the same course would do: the hours that stay counted and the topics
    /// the new group went through that would become a debt.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="toGroupId">The group to transfer to.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The transfer as it would be.</returns>
    [HttpGet("{contractId:guid}/transfer-preview")]
    [ProducesResponseType<TransferPreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> PreviewTransfer(Guid contractId, Guid toGroupId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new PreviewTransferQuery(contractId, toGroupId), cancellationToken));

    /// <summary>
    /// Transfers the student to another group of the same course: attended topics stay counted, and what the new group
    /// went through without them becomes a debt.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The group to transfer to.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The transfer as it was made.</returns>
    [HttpPost("{contractId:guid}/transfer")]
    [ProducesResponseType<TransferPreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Transfer(Guid contractId, TransferStudentCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));
}
