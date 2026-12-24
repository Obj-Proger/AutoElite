using AutoElite.Application.Places;

namespace AutoElite.Application.DrivingSlots.MoveDrivingSlot;

/// <summary>Changes where a window or a booked lesson starts.</summary>
/// <param name="SlotId">The identifier of the slot.</param>
/// <param name="PlaceId">The place of the catalogue; empty for none.</param>
/// <param name="PlaceText">A place typed by hand instead; empty for none.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record ChangeDrivingSlotPlaceCommand(Guid SlotId, Guid? PlaceId = null, string? PlaceText = null) : ICommand;

/// <summary>Handles <see cref="ChangeDrivingSlotPlaceCommand"/>.</summary>
internal sealed class ChangeDrivingSlotPlaceCommandHandler(
    DrivingSlotAccess slotAccess, IRepository<Place> placeRepository, ICurrentUser currentUser)
    : ICommandHandler<ChangeDrivingSlotPlaceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChangeDrivingSlotPlaceCommand command, CancellationToken cancellationToken)
    {
        var slotResult = await slotAccess.LoadManagedAsync(command.SlotId, cancellationToken);
        if (slotResult.IsFailure)
            return slotResult;

        var placeResult = await PlaceChecks.LoadAsync(
            placeRepository, command.PlaceId, command.PlaceText, DataScope.For(currentUser), cancellationToken);

        return placeResult.IsFailure ? placeResult : slotResult.Value.ChangePlace(placeResult.Value);
    }
}
