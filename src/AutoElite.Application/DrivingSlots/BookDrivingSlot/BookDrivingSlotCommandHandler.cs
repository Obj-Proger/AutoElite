using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Places;

namespace AutoElite.Application.DrivingSlots.BookDrivingSlot;

/// <summary>
/// Books the window for the caller's own contract within the limits of booking, or for a student of the staff without
/// them. In both cases the student must be free at that time, and a window held for another student is refused.
/// </summary>
internal sealed class BookDrivingSlotCommandHandler(
    IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    IRepository<Place> placeRepository,
    StudentBookings studentBookings,
    StaffBookings staffBookings,
    WindowOffers windowOffers,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<BookDrivingSlotCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(BookDrivingSlotCommand command, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(command.ContractId, cancellationToken);
        if (contract is null)
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        var slot = await slotRepository.GetByIdAsync(command.SlotId, cancellationToken);
        if (contract.StudentId == currentUser.GetRequiredUserId())
            return await BookOwnAsync(contract, slot, command.Comment, cancellationToken);

        // Anyone else without a right to the contract learns nothing about it, the slot included.
        if (!currentUser.IsInAnyRole(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator))
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        if (slot is null)
            return Result.Failure(ApplicationErrors.NotFound<DrivingSlot>());

        var bookingResult = await staffBookings.BookAsync(slot, contract.Id, command.Comment, cancellationToken);
        if (bookingResult.IsFailure || (command.PlaceId is null && string.IsNullOrWhiteSpace(command.PlaceText)))
            return bookingResult;

        var placeResult = await PlaceChecks.LoadAsync(
            placeRepository, command.PlaceId, command.PlaceText, DataScope.For(currentUser), cancellationToken);

        return placeResult.IsFailure ? placeResult : slot.ChangePlace(placeResult.Value);
    }

    private async Task<Result> BookOwnAsync(
        Contract contract, DrivingSlot? slot, string? comment, CancellationToken cancellationToken)
    {
        if (slot is null)
            return Result.Failure(ApplicationErrors.NotFound<DrivingSlot>());

        // The state is read before the booking: afterwards it would count itself.
        var limits = await studentBookings.CheckAsync(contract, slot, null, cancellationToken);

        var bookingResult = slot.Book(contract, timeProvider.GetUtcNow().UtcDateTime, null, comment);
        if (bookingResult.IsFailure)
            return bookingResult;

        // Checked after the domain rules, so that a slot that cannot be booked anyway reports why.
        if (await slotRepository.StudentHasBookingAtAsync(contract.StudentId, slot.Time, slot.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.DrivingSlot.StudentBusy);

        if (limits.IsFailure)
            return limits;

        await windowOffers.OnBookedAsync(contract, slot, cancellationToken);

        return Result.Success();
    }
}
