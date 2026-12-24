using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingSlots;

namespace AutoElite.Application.DrivingPractice;

/// <summary>
/// Books a window for a student on behalf of the school: the office for the contracts of its branches, an instructor for
/// their own students. The limits of booking do not apply to the staff: the pages only warn them.
/// </summary>
internal sealed class StaffBookings(
    IContractRepository contractRepository,
    IPracticeProfileRepository profileRepository,
    IDrivingSlotRepository slotRepository,
    WindowOffers windowOffers,
    ICurrentUser currentUser,
    IPermissions permissions,
    TimeProvider timeProvider)
{
    private static readonly UserRole[] _officeRoles = [UserRole.Administrator, UserRole.Manager];

    /// <summary>Books the window.</summary>
    /// <param name="slot">The window.</param>
    /// <param name="contractId">The contract of the student.</param>
    /// <param name="comment">A comment to the booking, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> BookAsync(DrivingSlot slot, Guid contractId, string? comment, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(contractId, cancellationToken);
        if (contract is null)
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        var access = await CheckAccessAsync(slot, contract, cancellationToken);
        if (access.IsFailure)
            return access;

        var booking = slot.Book(contract, timeProvider.GetUtcNow().UtcDateTime, currentUser.GetRequiredUserId(), comment);
        if (booking.IsFailure)
            return booking;

        // Checked after the domain rules, so that a slot that cannot be booked anyway reports why.
        if (await slotRepository.StudentHasBookingAtAsync(contract.StudentId, slot.Time, slot.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.DrivingSlot.StudentBusy);

        await windowOffers.OnBookedAsync(contract, slot, cancellationToken);

        return Result.Success();
    }

    private async Task<Result> CheckAccessAsync(DrivingSlot slot, Contract contract, CancellationToken cancellationToken)
    {
        if (currentUser.IsInAnyRole(_officeRoles) && DataScope.For(currentUser).Includes(contract.BranchId))
        {
            return await permissions.AllowsAsync(Permission.ManageDrivingBookings, _officeRoles, cancellationToken)
                ? Result.Success()
                : Result.Failure(ApplicationErrors.Auth.PermissionNotGranted);
        }

        // An instructor books only their own students and only on their own windows.
        var callerId = currentUser.GetRequiredUserId();
        if (!currentUser.IsInRole(UserRole.DrivingInstructor))
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        if (slot.InstructorId != callerId)
            return Result.Failure(ApplicationErrors.NotFound<DrivingSlot>());

        var profile = await profileRepository.GetOfContractAsync(contract.Id, cancellationToken);

        return profile?.InstructorId == callerId
            ? Result.Success()
            : Result.Failure(ApplicationErrors.DrivingPractice.NotYourStudent);
    }
}
