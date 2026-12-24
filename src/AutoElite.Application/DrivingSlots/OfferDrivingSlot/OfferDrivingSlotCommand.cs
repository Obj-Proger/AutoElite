namespace AutoElite.Application.DrivingSlots.OfferDrivingSlot;

/// <summary>
/// Opens a driving window that students can book (FR-6.3): an instructor for themselves, the office for an instructor of
/// their branch. The window takes the licence category and the gearbox of the vehicle, so only students whose contract
/// matches can book it. With a contract the window is booked for its student at once.
/// </summary>
/// <param name="VehicleId">A vehicle in service of the branch or a shared one.</param>
/// <param name="StartUtc">The start, in UTC and in the future.</param>
/// <param name="EndUtc">The end, in UTC; the window lasts at most 4 hours.</param>
/// <param name="PlaceId">The place of the catalogue where the lesson starts; empty for none.</param>
/// <param name="PlaceText">A place typed by hand instead of one from the catalogue; empty for none.</param>
/// <param name="InstructorId">The instructor, chosen by the office; empty for the caller.</param>
/// <param name="ContractId">The contract to book the window for; empty to leave it free.</param>
/// <param name="Comment">A comment to the booking; empty for none.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record OfferDrivingSlotCommand(
    Guid VehicleId,
    DateTime StartUtc,
    DateTime EndUtc,
    Guid? PlaceId = null,
    string? PlaceText = null,
    Guid? InstructorId = null,
    Guid? ContractId = null,
    string? Comment = null) : ICommand<Guid>;
