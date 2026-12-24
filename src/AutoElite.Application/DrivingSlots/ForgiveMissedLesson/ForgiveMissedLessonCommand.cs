using AutoElite.Application.Contracts;

namespace AutoElite.Application.DrivingSlots.ForgiveMissedLesson;

/// <summary>
/// Takes back what followed a late cancellation or a no-show: returns the burned hours or takes the charged service off
/// the contract, with a reason. The student is notified.
/// </summary>
/// <param name="SlotId">The slot of the lesson.</param>
/// <param name="BookingId">The booking of the lesson.</param>
/// <param name="Reason">Why. Required.</param>
[RequireRoles(UserRole.Manager, UserRole.Administrator)]
public sealed record ForgiveMissedLessonCommand(Guid SlotId, Guid BookingId, string? Reason) : ICommand;

/// <summary>Handles <see cref="ForgiveMissedLessonCommand"/>.</summary>
internal sealed class ForgiveMissedLessonCommandHandler(
    IDrivingSlotRepository slotRepository,
    ContractAccess contractAccess,
    DrivingSlotAccess slotAccess,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<ForgiveMissedLessonCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ForgiveMissedLessonCommand command, CancellationToken cancellationToken)
    {
        var slot = await slotRepository.GetByIdAsync(command.SlotId, cancellationToken);
        var booking = slot?.Bookings.SingleOrDefault(item => item.Id == command.BookingId);
        if (slot is null || booking is null)
            return Result.Failure(ApplicationErrors.NotFound<DrivingBooking>());

        // The office of the contract decides, whatever branch the vehicle belongs to.
        var contractResult = await contractAccess.LoadAsync(booking.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure(ApplicationErrors.NotFound<DrivingBooking>());

        if (!await slotAccess.MayManageAsync(cancellationToken))
            return Result.Failure(ApplicationErrors.Auth.PermissionNotGranted);

        return slot.ForgiveMissedLesson(
            booking.Id, contractResult.Value, currentUser.GetRequiredUserId(), command.Reason, timeProvider.GetUtcNow().UtcDateTime);
    }
}
