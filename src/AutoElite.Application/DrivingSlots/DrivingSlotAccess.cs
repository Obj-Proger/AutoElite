namespace AutoElite.Application.DrivingSlots;

/// <summary>
/// Loads a slot for an action of its instructor or of the office. For anyone else the slot is reported as not found, so
/// that its existence is not revealed.
/// </summary>
internal sealed class DrivingSlotAccess(
    IDrivingSlotRepository slotRepository,
    IRepository<Vehicle> vehicleRepository,
    ICurrentUser currentUser,
    IPermissions permissions)
{
    private static readonly UserRole[] _officeRoles = [UserRole.Administrator, UserRole.Manager];

    /// <summary>Loads the slot if the caller is its instructor.</summary>
    /// <param name="slotId">The identifier of the slot.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<DrivingSlot>> LoadOwnAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await slotRepository.GetByIdAsync(slotId, cancellationToken);

        return slot is not null && slot.InstructorId == currentUser.GetRequiredUserId()
            ? slot
            : Result.Failure<DrivingSlot>(ApplicationErrors.NotFound<DrivingSlot>());
    }

    /// <summary>
    /// Loads the slot if the caller is its instructor, or works in the office of the branch of its vehicle and may manage
    /// bookings.
    /// </summary>
    /// <param name="slotId">The identifier of the slot.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<DrivingSlot>> LoadManagedAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await slotRepository.GetByIdAsync(slotId, cancellationToken);
        if (slot is null)
            return Result.Failure<DrivingSlot>(ApplicationErrors.NotFound<DrivingSlot>());

        if (slot.InstructorId == currentUser.UserId)
            return slot;

        var vehicle = await vehicleRepository.GetByIdAsync(slot.VehicleId, cancellationToken);
        if (!IsOffice || !DataScope.For(currentUser).Includes(vehicle?.BranchId))
            return Result.Failure<DrivingSlot>(ApplicationErrors.NotFound<DrivingSlot>());

        return await MayManageAsync(cancellationToken)
            ? slot
            : Result.Failure<DrivingSlot>(ApplicationErrors.Auth.PermissionNotGranted);
    }

    /// <summary>Gets whether the caller works in the office.</summary>
    public bool IsOffice => currentUser.IsInAnyRole(_officeRoles);

    /// <summary>Determines whether the school lets the caller manage the bookings of others.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<bool> MayManageAsync(CancellationToken cancellationToken) =>
        permissions.AllowsAsync(Permission.ManageDrivingBookings, _officeRoles, cancellationToken);
}
