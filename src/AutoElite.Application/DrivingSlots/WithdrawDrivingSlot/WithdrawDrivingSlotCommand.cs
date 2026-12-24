namespace AutoElite.Application.DrivingSlots.WithdrawDrivingSlot;

/// <summary>
/// Withdraws an available or booked slot with a reason: an instructor their own, the office one of its branches. A booking
/// of the slot is cancelled and the student is notified.
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="Reason">Why the slot is withdrawn. Required.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record WithdrawDrivingSlotCommand(Guid SlotId, string? Reason) : ICommand;
