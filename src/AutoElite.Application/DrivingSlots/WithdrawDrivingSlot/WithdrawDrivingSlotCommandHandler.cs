using AutoElite.Application.DrivingPractice;

namespace AutoElite.Application.DrivingSlots.WithdrawDrivingSlot;

/// <summary>Withdraws the caller's slot.</summary>
internal sealed class WithdrawDrivingSlotCommandHandler(
    DrivingSlotAccess slotAccess,
    WindowOffers windowOffers,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<WithdrawDrivingSlotCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(WithdrawDrivingSlotCommand command, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadManagedAsync(command.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return slotResult;

        var result = slotResult.Value.Withdraw(
            currentUser.GetRequiredUserId(), command.Reason, timeProvider.GetUtcNow().UtcDateTime);
        if (result.IsSuccess)
            await windowOffers.OnClosedAsync(command.SlotId, cancellationToken);

        return result;
    }
}
