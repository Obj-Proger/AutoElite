using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots.MoveDrivingSlot;

/// <summary>
/// Moves a window or a booked lesson that has not started to another time, and by the office to another instructor and
/// vehicle too. The student and the instructors of a booked lesson are notified.
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="StartUtc">The new start, in UTC and in the future.</param>
/// <param name="EndUtc">The new end, in UTC.</param>
/// <param name="InstructorId">Another instructor, chosen by the office; empty to keep the instructor.</param>
/// <param name="VehicleId">Another vehicle; empty to keep the vehicle.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record MoveDrivingSlotCommand(
    Guid SlotId, DateTime StartUtc, DateTime EndUtc, Guid? InstructorId = null, Guid? VehicleId = null) : ICommand;

/// <summary>
/// Handles <see cref="MoveDrivingSlotCommand"/>: checks that the instructor, the vehicle and the student are free at the
/// new time. The limits of booking do not apply, since the student did not choose the time.
/// </summary>
internal sealed class MoveDrivingSlotCommandHandler(
    DrivingSlotAccess slotAccess,
    IDrivingSlotRepository slotRepository,
    IRepository<Vehicle> vehicleRepository,
    DrivingInstructors instructors,
    WindowOffers windowOffers,
    VehicleAvailability availability,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<MoveDrivingSlotCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(MoveDrivingSlotCommand command, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadManagedAsync(command.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return slotResult;

        var slot = slotResult.Value;
        var instructorId = command.InstructorId ?? slot.InstructorId;
        if (instructorId != slot.InstructorId)
        {
            if (!slotAccess.IsOffice)
                return Result.Failure(ApplicationErrors.DrivingPractice.OnlyOfficeChangesInstructor);

            var instructorResult = await instructors.CheckInScopeAsync(instructorId, cancellationToken);
            if (instructorResult.IsFailure)
                return instructorResult;
        }

        var vehicleId = command.VehicleId ?? slot.VehicleId;
        var vehicle = await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken);
        if (vehicle is null || (vehicleId != slot.VehicleId && !DataScope.For(currentUser).Includes(vehicle.BranchId)))
            return Result.Failure(ApplicationErrors.NotFound<Vehicle>());

        var timeResult = TimeInterval.Create(command.StartUtc, command.EndUtc);
        if (timeResult.IsFailure)
            return timeResult;

        var moveResult = slot.Move(
            instructorId, vehicle, timeResult.Value, currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime);
        if (moveResult.IsFailure)
            return moveResult;

        var usableResult = await availability.CheckAsync(vehicle, timeResult.Value, cancellationToken);
        if (usableResult.IsFailure)
            return usableResult;

        if (await slotRepository.HasOverlapAsync(instructorId, vehicleId, timeResult.Value, slot.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.DrivingSlot.TimeConflict);

        if (slot.CurrentBooking is { } booking)
        {
            return await slotRepository.StudentHasBookingAtAsync(booking.StudentId, slot.Time, slot.Id, cancellationToken)
                ? Result.Failure(ApplicationErrors.DrivingPractice.StudentBusy)
                : Result.Success();
        }

        await windowOffers.OnClosedAsync(slot.Id, cancellationToken);
        await windowOffers.OfferAsync([slot], null, cancellationToken);

        return Result.Success();
    }
}
