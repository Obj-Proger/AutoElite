namespace AutoElite.Application.DrivingSlots.BookDrivingSlot;

/// <summary>
/// Books an available window for a contract (FR-6.4): a student for a contract of their own within the limits of the
/// school, an instructor for their own student on their own window, the office for a contract of its branches. The
/// vehicle must match the licence category and the gearbox of the contract.
/// </summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="ContractId">An active contract of the student.</param>
/// <param name="Comment">A comment for the other side, such as what to practise; empty for none.</param>
/// <param name="PlaceId">Another place of the catalogue to meet at, set by the staff; empty to keep the place of the window.</param>
/// <param name="PlaceText">Another place typed by hand, set by the staff; empty to keep the place of the window.</param>
[RequireRoles(UserRole.Student, UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record BookDrivingSlotCommand(
    Guid SlotId, Guid ContractId, string? Comment = null, Guid? PlaceId = null, string? PlaceText = null) : ICommand;
