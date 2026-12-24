using AutoElite.API.Common;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.DrivingSlots;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The practice of students around the driving slots: the hours and the limits of a contract, the own instructor, the
/// skills, the waiting list, the typical week of an instructor and the columns of the office schedule.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/driving-practice")]
public sealed class DrivingPracticeController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>
    /// Reads where the practice of a contract stands: the hours, the limits of booking, the own instructor and the waiting
    /// list. A student reads their own contract, an instructor those they teach, the office those of its branches.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The practice of the contract.</returns>
    [HttpGet("contracts/{contractId:guid}")]
    [ProducesResponseType<ContractPractice>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetContractPractice(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractPracticeQuery(contractId), cancellationToken));

    /// <summary>Reads the driving lessons of a contract, the latest first, cancelled and missed ones included.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The lessons.</returns>
    [HttpGet("contracts/{contractId:guid}/lessons")]
    [ProducesResponseType<IReadOnlyList<StudentDrivingLessonItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetContractLessons(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetContractDrivingLessonsQuery(contractId), cancellationToken));

    /// <summary>Reads the grades of every skill by lesson; a student sees only the skills the instructor opened.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The skills in the order of the school.</returns>
    [HttpGet("contracts/{contractId:guid}/skills")]
    [ProducesResponseType<IReadOnlyList<SkillProgressItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetSkills(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetSkillProgressQuery(contractId), cancellationToken));

    /// <summary>Sets the skills whose grades the student sees; the others are closed.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The open skills.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("contracts/{contractId:guid}/open-skills")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> OpenSkills(Guid contractId, OpenSkillsCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>
    /// Lists the instructors a student can have as their own, with a vehicle, the rating and the free windows.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The instructors.</returns>
    [HttpGet("contracts/{contractId:guid}/instructor-options")]
    [ProducesResponseType<IReadOnlyList<InstructorOption>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetInstructorOptions(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetInstructorOptionsQuery(contractId), cancellationToken));

    /// <summary>
    /// Sets the own instructor of a student. The student changes it where the school allows; both instructors and the
    /// manager are notified, and the lessons already booked stay.
    /// </summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The instructor and the reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("contracts/{contractId:guid}/instructor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ChooseInstructor(
        Guid contractId, ChooseOwnInstructorCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Takes a student without an own instructor by the signed-in instructor.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("contracts/{contractId:guid}/take")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> TakeStudent(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new TakeStudentCommand(contractId), cancellationToken));

    /// <summary>Leaves a student without an own instructor, with the reason.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("contracts/{contractId:guid}/release")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ReleaseStudent(
        Guid contractId, ReleaseStudentCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Tells the staff what limit of the school a booking would pass; the booking is still allowed.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="instructorId">The instructor of the lesson.</param>
    /// <param name="startUtc">The start of the lesson, in UTC.</param>
    /// <param name="endUtc">The end of the lesson, in UTC.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The notice, empty when the booking is within the limits.</returns>
    [HttpGet("contracts/{contractId:guid}/booking-notice")]
    [ProducesResponseType<BookingNotice>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetBookingNotice(
        Guid contractId, Guid instructorId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetBookingNoticeQuery(contractId, instructorId, startUtc, endUtc), cancellationToken));

    /// <summary>Puts a student on the waiting list for free windows, or changes what they wait for.</summary>
    /// <param name="contractId">The contract; it takes the place of the one in the body.</param>
    /// <param name="command">The instructor, the days, the hours and the last day.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("contracts/{contractId:guid}/waiting-list")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> JoinWaitingList(
        Guid contractId, JoinWaitingListCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { ContractId = contractId }, cancellationToken));

    /// <summary>Takes a student off the waiting list; a window held for them is offered on.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("contracts/{contractId:guid}/waiting-list")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> LeaveWaitingList(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new LeaveWaitingListCommand(contractId), cancellationToken));

    /// <summary>
    /// Turns down the window held for a student; it is offered to the next, and the student stays on the list.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("contracts/{contractId:guid}/waiting-list/pass")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> PassOfferedWindow(Guid contractId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new PassOfferedWindowCommand(contractId), cancellationToken));

    /// <summary>Lists the students of the signed-in instructor, or those who have no own instructor yet.</summary>
    /// <param name="withoutInstructor">Whether to list the students without an own instructor instead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The students by name.</returns>
    [HttpGet("students")]
    [ProducesResponseType<IReadOnlyList<PracticeStudentItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyStudents(bool withoutInstructor, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetMyPracticeStudentsQuery(withoutInstructor), cancellationToken));

    /// <summary>Reads the typical week of an instructor.</summary>
    /// <param name="instructorId">The instructor, named by the office; without one, the signed-in instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The week, empty until it is set.</returns>
    [HttpGet("typical-week")]
    [ProducesResponseType<TypicalWeekAnswer>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetTypicalWeek(Guid? instructorId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetTypicalWeekQuery(instructorId), cancellationToken));

    /// <summary>
    /// Saves the typical week of an instructor and, if asked, opens its windows for the booking horizon at once. Windows
    /// already open stay as they are.
    /// </summary>
    /// <param name="command">The week, the instructor named by the office and whether to open the windows now.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>What was opened, or will be.</returns>
    [HttpPut("typical-week")]
    [ProducesResponseType<TypicalWeekPreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SaveTypicalWeek(SaveTypicalWeekCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command, cancellationToken));

    /// <summary>Shows which windows a typical week would open and which are skipped, and why; nothing is saved.</summary>
    /// <param name="query">The week and the instructor named by the office.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The windows to open and those skipped.</returns>
    [HttpPost("typical-week/preview")]
    [ProducesResponseType<TypicalWeekPreview>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> PreviewTypicalWeek(PreviewTypicalWeekQuery query, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(query, cancellationToken));

    /// <summary>Reads the instructors and the vehicles of the office schedule, one column each.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The columns.</returns>
    [HttpGet("schedule-columns")]
    [ProducesResponseType<ScheduleColumns>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScheduleColumns(CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetScheduleColumnsQuery(), cancellationToken));
}
