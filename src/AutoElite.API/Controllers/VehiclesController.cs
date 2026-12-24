using AutoElite.API.Common;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Vehicles;
using AutoElite.Application.Vehicles.DeactivateVehicle;
using AutoElite.Application.Vehicles.GetVehicle;
using AutoElite.Application.Vehicles.GetVehicles;
using AutoElite.Application.Vehicles.ReactivateVehicle;
using AutoElite.Application.Vehicles.RegisterVehicle;
using AutoElite.Application.Vehicles.UpdateVehicle;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The vehicles of the school with their papers, services, repairs and journals: read by the office and driving instructors,
/// managed by administrators; an instructor keeps the journal of their own vehicle.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/vehicles")]
public sealed class VehiclesController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Lists the vehicles.</summary>
    /// <param name="category">The licence category of the vehicles.</param>
    /// <param name="transmission">The transmission of the vehicles.</param>
    /// <param name="branchId">The branch of the vehicles.</param>
    /// <param name="isActive">Whether the vehicles are in use; all when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The vehicles.</returns>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<VehicleItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVehicles(
        LicenseCategory? category,
        Transmission? transmission,
        Guid? branchId,
        bool? isActive,
        CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetVehiclesQuery(category, transmission, branchId, isActive), cancellationToken));

    /// <summary>Reads a vehicle.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The vehicle.</returns>
    [HttpGet("{vehicleId:guid}")]
    [ProducesResponseType<VehicleItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetVehicle(Guid vehicleId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetVehicleQuery(vehicleId), cancellationToken));

    /// <summary>Registers a vehicle.</summary>
    /// <param name="command">The plate, the make, the model, the year, the category, the transmission and the branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the vehicle.</returns>
    [HttpPost]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RegisterVehicle(RegisterVehicleCommand command, CancellationToken cancellationToken) =>
        RespondCreated(await dispatcher.Send(command, cancellationToken), nameof(GetVehicle), "vehicleId");

    /// <summary>Changes a vehicle.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="command">The plate, the make, the model, the year, the category, the transmission and the branch.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{vehicleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateVehicle(Guid vehicleId, UpdateVehicleCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { VehicleId = vehicleId }, cancellationToken));

    /// <summary>Takes a vehicle out of use.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{vehicleId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Deactivate(Guid vehicleId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeactivateVehicleCommand(vehicleId), cancellationToken));

    /// <summary>Puts a vehicle back in use.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPost("{vehicleId:guid}/reactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Reactivate(Guid vehicleId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ReactivateVehicleCommand(vehicleId), cancellationToken));

    /// <summary>Lists the fleet with what needs attention: papers and services that are due, repairs and lessons to move.</summary>
    /// <param name="category">The licence category of the vehicles.</param>
    /// <param name="transmission">The transmission of the vehicles.</param>
    /// <param name="branchId">The branch of the vehicles.</param>
    /// <param name="isActive">Whether the vehicles are in use; all when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The vehicles, sorted by plate.</returns>
    [HttpGet("fleet")]
    [ProducesResponseType<IReadOnlyList<FleetVehicleItem>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFleet(
        LicenseCategory? category, Transmission? transmission, Guid? branchId, bool? isActive, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetFleetQuery(category, transmission, branchId, isActive), cancellationToken));

    /// <summary>Reads the card of a vehicle: its papers, planned services and journal.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The card.</returns>
    [HttpGet("{vehicleId:guid}/card")]
    [ProducesResponseType<VehicleCard>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetCard(Guid vehicleId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new GetVehicleCardQuery(vehicleId), cancellationToken));

    /// <summary>Gives a vehicle to an instructor to look after, or makes it shared.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="command">The instructor; empty to share the vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{vehicleId:guid}/instructor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> AssignInstructor(
        Guid vehicleId, AssignVehicleInstructorCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { VehicleId = vehicleId }, cancellationToken));

    /// <summary>Records the mileage of a vehicle.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="command">The reading, and whether it corrects a mistake.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{vehicleId:guid}/odometer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> RecordOdometer(
        Guid vehicleId, RecordVehicleOdometerCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { VehicleId = vehicleId }, cancellationToken));

    /// <summary>Counts the free windows a repair on these days closes and the lessons it leaves to move.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="from">The first day without the vehicle.</param>
    /// <param name="until">The day it is expected back.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The numbers.</returns>
    [HttpGet("{vehicleId:guid}/repair-preview")]
    [ProducesResponseType<WindowChangeSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> PreviewRepair(Guid vehicleId, DateOnly from, DateOnly until, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new PreviewVehicleRepairQuery(vehicleId, from, until), cancellationToken));

    /// <summary>Sends a vehicle to a repair, or changes its days: the free windows on them close.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="command">The days and the reason.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The windows closed and opened and the lessons to move.</returns>
    [HttpPut("{vehicleId:guid}/repair")]
    [ProducesResponseType<WindowChangeSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SendToRepair(
        Guid vehicleId, SendVehicleToRepairCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { VehicleId = vehicleId }, cancellationToken));

    /// <summary>Returns a vehicle from its repair, or calls off a planned one: its windows open again.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The windows closed and opened and the lessons to move.</returns>
    [HttpDelete("{vehicleId:guid}/repair")]
    [ProducesResponseType<WindowChangeSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> ReturnFromRepair(Guid vehicleId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new ReturnVehicleFromRepairCommand(vehicleId), cancellationToken));

    /// <summary>Plans a service of a vehicle, or changes its plan.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="workId">The kind of work; it takes the place of the one in the body.</param>
    /// <param name="command">How often it is done, and when it was last.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("{vehicleId:guid}/maintenance/{workId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> PlanMaintenance(
        Guid vehicleId, Guid workId, PlanVehicleMaintenanceCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { VehicleId = vehicleId, WorkId = workId }, cancellationToken));

    /// <summary>Stops planning a service of a vehicle; its journal stays.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="workId">The kind of work.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("{vehicleId:guid}/maintenance/{workId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> StopMaintenance(Guid vehicleId, Guid workId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new StopVehicleMaintenanceCommand(vehicleId, workId), cancellationToken));

    /// <summary>Adds a paper to a vehicle; an earlier one of the same kind stays as history.</summary>
    /// <param name="vehicleId">The vehicle; it takes the place of the one in the body.</param>
    /// <param name="command">The kind, the number, the days it is valid and a note.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the paper, to attach its files to.</returns>
    [HttpPost("{vehicleId:guid}/papers")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> AddPaper(Guid vehicleId, AddVehiclePaperCommand command, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(command with { VehicleId = vehicleId }, cancellationToken), nameof(GetCard), new { vehicleId });

    /// <summary>Changes a paper of a vehicle.</summary>
    /// <param name="paperId">The paper; it takes the place of the one in the body.</param>
    /// <param name="command">The number, the days it is valid and a note.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("papers/{paperId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdatePaper(Guid paperId, UpdateVehiclePaperCommand command, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(command with { PaperId = paperId }, cancellationToken));

    /// <summary>Deletes a paper recorded by mistake, with its files.</summary>
    /// <param name="paperId">The paper.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("papers/{paperId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> DeletePaper(Guid paperId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteVehiclePaperCommand(paperId), cancellationToken));

    /// <summary>Adds an entry to the journal of a vehicle.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="entry">What happened, when, at what mileage and what it cost.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The identifier of the entry, to attach its files to.</returns>
    [HttpPost("{vehicleId:guid}/events")]
    [ProducesResponseType<CreatedResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> RecordEvent(Guid vehicleId, VehicleEventInput entry, CancellationToken cancellationToken) =>
        RespondCreatedIn(
            await dispatcher.Send(new RecordVehicleEventCommand(vehicleId, entry), cancellationToken), nameof(GetCard), new { vehicleId });

    /// <summary>Changes an entry of the journal: an administrator any, an instructor their own.</summary>
    /// <param name="eventId">The entry.</param>
    /// <param name="entry">What happened, when, at what mileage and what it cost.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpPut("events/{eventId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> UpdateEvent(Guid eventId, VehicleEventInput entry, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new UpdateVehicleEventCommand(eventId, entry), cancellationToken));

    /// <summary>Deletes an entry of the journal with its files.</summary>
    /// <param name="eventId">The entry.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    [HttpDelete("events/{eventId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> DeleteEvent(Guid eventId, CancellationToken cancellationToken) =>
        Respond(await dispatcher.Send(new DeleteVehicleEventCommand(eventId), cancellationToken));
}
