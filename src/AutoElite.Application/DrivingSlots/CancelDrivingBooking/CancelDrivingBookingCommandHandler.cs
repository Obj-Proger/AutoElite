using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots.CancelDrivingBooking;

/// <summary>
/// Checks that the caller may cancel the booking, cancels it on the terms of the school and offers the window to the
/// waiting list. A manager cancels a student's booking only while the school allows managers to manage bookings.
/// </summary>
internal sealed class CancelDrivingBookingCommandHandler(
    IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    MissedLessons missedLessons,
    WindowOffers windowOffers,
    VehicleAvailability availability,
    ICurrentUser currentUser,
    IPermissions permissions,
    TimeProvider timeProvider) : ICommandHandler<CancelDrivingBookingCommand>
{
    private static readonly UserRole[] _staffRoles = [UserRole.Administrator, UserRole.Manager];

    /// <inheritdoc />
    public async Task<Result> Handle(CancelDrivingBookingCommand command, CancellationToken cancellationToken)
    {
        var slot = await slotRepository.GetByIdAsync(command.SlotId, cancellationToken);
        if (slot is null)
            return Result.Failure(ApplicationErrors.NotFound<DrivingSlot>());

        var access = await CheckAccessAsync(slot, cancellationToken);
        if (access is not null)
            return Result.Failure(access);

        var contractResult = await BookedContract.LoadAsync(slot, contractRepository, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var contract = contractResult.Value;
        var result = slot.CancelBooking(
            contract, currentUser.GetRequiredUserId(), command.Reason, await missedLessons.TermsAsync(cancellationToken),
            timeProvider.GetUtcNow().UtcDateTime);
        if (result.IsSuccess)
        {
            await availability.PauseUnusableAsync([slot], cancellationToken);
            await windowOffers.OfferAsync([slot], contract.StudentId, cancellationToken);
        }

        return result;
    }

    /// <summary>Decides whether the caller may cancel the booking of the slot.</summary>
    /// <returns>
    /// <see langword="null"/> if they may; not found for a slot that is not theirs and outside their scope, so that its
    /// existence is not revealed; a missing permission for staff whose school does not allow it.
    /// </returns>
    private async Task<Error?> CheckAccessAsync(DrivingSlot slot, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        if (slot.InstructorId == callerId)
            return null;

        if (slot.CurrentBooking is not { } booking)
            return ApplicationErrors.NotFound<DrivingSlot>();

        if (booking.StudentId == callerId)
            return null;

        if (!currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager))
            return ApplicationErrors.NotFound<DrivingSlot>();

        var contract = await contractRepository.GetByIdAsync(booking.ContractId, cancellationToken);
        if (contract is null || !DataScope.For(currentUser).Includes(contract.BranchId))
            return ApplicationErrors.NotFound<DrivingSlot>();

        return await permissions.AllowsAsync(Permission.ManageDrivingBookings, _staffRoles, cancellationToken)
            ? null
            : ApplicationErrors.Auth.PermissionNotGranted;
    }
}
