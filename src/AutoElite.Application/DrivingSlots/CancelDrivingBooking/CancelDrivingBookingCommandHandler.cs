using AutoElite.Application.Contracts;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingSlots.CancelDrivingBooking;

/// <summary>
/// Checks that the caller may cancel the booking and cancels it under the school's cancellation notice. A manager cancels
/// a student's booking only while the school allows managers to manage bookings.
/// </summary>
internal sealed class CancelDrivingBookingCommandHandler(
    IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    SchoolSettingsProvider settingsProvider,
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

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return slot.CancelBooking(
            currentUser.GetRequiredUserId(), command.Reason, settings.StudentCancellationNotice, timeProvider.GetUtcNow().UtcDateTime);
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
