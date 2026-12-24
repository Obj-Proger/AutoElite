using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Places;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots.OfferDrivingSlot;

/// <summary>
/// Checks that the instructor, the vehicle and the place are visible to the caller and that the instructor and the
/// vehicle are free at that time, opens the window and either books it or offers it to the waiting list.
/// </summary>
internal sealed class OfferDrivingSlotCommandHandler(
    IDrivingSlotRepository slotRepository,
    IRepository<Vehicle> vehicleRepository,
    IRepository<Place> placeRepository,
    DrivingSlotAccess slotAccess,
    DrivingInstructors instructors,
    StaffBookings staffBookings,
    WindowOffers windowOffers,
    VehicleAvailability availability,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<OfferDrivingSlotCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(OfferDrivingSlotCommand command, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);

        var instructorResult = await InstructorAsync(command.InstructorId, cancellationToken);
        if (instructorResult.IsFailure)
            return Result.Failure<Guid>(instructorResult.Error);

        var vehicle = await vehicleRepository.GetByIdAsync(command.VehicleId, cancellationToken);
        if (vehicle is null || !scope.Includes(vehicle.BranchId))
            return Result.Failure<Guid>(ApplicationErrors.NotFound<Vehicle>());

        var placeResult = await PlaceChecks.LoadAsync(
            placeRepository, command.PlaceId, command.PlaceText, scope, cancellationToken);
        if (placeResult.IsFailure)
            return Result.Failure<Guid>(placeResult.Error);

        var timeResult = TimeInterval.Create(command.StartUtc, command.EndUtc);
        if (timeResult.IsFailure)
            return Result.Failure<Guid>(timeResult.Error);

        var instructorId = instructorResult.Value;
        var slotResult = DrivingSlot.Offer(
            instructorId, vehicle, placeResult.Value, timeResult.Value, timeProvider.GetUtcNow().UtcDateTime);
        if (slotResult.IsFailure)
            return Result.Failure<Guid>(slotResult.Error);

        var usableResult = await availability.CheckAsync(vehicle, timeResult.Value, cancellationToken);
        if (usableResult.IsFailure)
            return Result.Failure<Guid>(usableResult.Error);

        if (await slotRepository.HasOverlapAsync(instructorId, vehicle.Id, timeResult.Value, null, cancellationToken))
            return Result.Failure<Guid>(ApplicationErrors.DrivingSlot.TimeConflict);

        var slot = slotResult.Value;
        slotRepository.Add(slot);

        if (command.ContractId is { } contractId)
        {
            var bookingResult = await staffBookings.BookAsync(slot, contractId, command.Comment, cancellationToken);
            if (bookingResult.IsFailure)
                return Result.Failure<Guid>(bookingResult.Error);
        }
        else
        {
            await windowOffers.OfferAsync([slot], null, cancellationToken);
        }

        return slot.Id;
    }

    /// <summary>Decides whose window it is.</summary>
    private async Task<Result<Guid>> InstructorAsync(Guid? instructorId, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        if ((instructorId ?? callerId) == callerId && currentUser.IsInRole(UserRole.DrivingInstructor))
            return callerId;

        if (!slotAccess.IsOffice)
            return Result.Failure<Guid>(ApplicationErrors.DrivingPractice.NotADrivingInstructor);

        if (!await slotAccess.MayManageAsync(cancellationToken))
            return Result.Failure<Guid>(ApplicationErrors.Auth.PermissionNotGranted);

        var checkedId = instructorId ?? Guid.Empty;
        var result = await instructors.CheckInScopeAsync(checkedId, cancellationToken);

        return result.IsSuccess ? checkedId : Result.Failure<Guid>(result.Error);
    }
}
